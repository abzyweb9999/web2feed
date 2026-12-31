using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using AiApiApp.Models;
using HtmlAgilityPack;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace AiApiApp.Services;

/// <summary>
/// Service for converting HTML strings into structured content blocks and then into native MAUI views.
/// </summary>
public interface IHtmlViewBuilderService
{
    /// <summary>
    /// Parses an HTML string into a list of structured content blocks.
    /// </summary>
    List<HtmlContentBlock> ParseHtml(string? html, string? baseUrl = null);

    /// <summary>
    /// Builds a collection of MAUI views from a list of structured content blocks.
    /// </summary>
    IEnumerable<View> BuildViews(List<HtmlContentBlock> blocks);

    /// <summary>
    /// Helper to deserialize blocks from a JSON string.
    /// </summary>
    List<HtmlContentBlock> DeserializeBlocks(string? json);
}

public class HtmlViewBuilderService : IHtmlViewBuilderService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private List<TextSegment> _currentSegments = new();
    private List<HtmlContentBlock> _blocks = new();
    private string? _baseUrl;

    public List<HtmlContentBlock> ParseHtml(string? html, string? baseUrl = null)
    {
        if (string.IsNullOrWhiteSpace(html))
            return new List<HtmlContentBlock>();

        _blocks = new List<HtmlContentBlock>();
        _currentSegments = new List<TextSegment>();
        _baseUrl = baseUrl;

        try
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            ProcessRecursive(doc.DocumentNode);
            FlushSegments();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HtmlViewBuilderService] Parse error: {ex.Message}");
            _blocks.Clear();
            _blocks.Add(new ParagraphBlock { Segments = new List<TextSegment> { new TextSegment { Text = html ?? string.Empty } } });
        }

        return _blocks;
    }

    private void ProcessRecursive(HtmlNode node)
    {
        if (node.NodeType == HtmlNodeType.Text)
        {
            var text = HtmlEntity.DeEntitize(node.InnerText);
            if (!string.IsNullOrWhiteSpace(text) || (text.Contains(" ") && _currentSegments.Any()))
            {
                _currentSegments.Add(new TextSegment { Text = text });
            }
            return;
        }

        if (node.NodeType != HtmlNodeType.Element) return;

        var tagName = node.Name.ToLowerInvariant();

        switch (tagName)
        {
            case "h1":
            case "h2":
            case "h3":
            case "h4":
            case "h5":
            case "h6":
                FlushSegments();
                _blocks.Add(new HeaderBlock
                {
                    Text = HtmlEntity.DeEntitize(node.InnerText).Trim(),
                    Level = int.TryParse(tagName.Substring(1), out var level) ? level : 1
                });
                break;

            case "p":
            case "div":
            case "section":
            case "article":
            case "header":
            case "footer":
            case "table":
            case "tr":
            case "li":
            case "main":
            case "aside":
                // Standard block elements
                bool isListItem = tagName == "li";
                bool isTableRow = tagName == "tr";
                
                if (!isListItem && !isTableRow) FlushSegments();
                
                if (isListItem)
                {
                    FlushSegments();
                    _currentSegments.Add(new TextSegment { Text = "• ", IsBold = true });
                }

                foreach (var child in node.ChildNodes)
                {
                    ProcessRecursive(child);
                }
                
                if (isListItem || isTableRow) FlushSegments();
                else FlushSegments();
                break;

            case "br":
                _currentSegments.Add(new TextSegment { IsLineBreak = true });
                break;

            case "hr":
                FlushSegments();
                _blocks.Add(new DividerBlock());
                break;

            case "ul":
            case "ol":
                FlushSegments();
                foreach (var child in node.ChildNodes) ProcessRecursive(child);
                FlushSegments();
                break;

            case "img":
                FlushSegments();
                var src = node.GetAttributeValue("src", "");
                var alt = node.GetAttributeValue("alt", "");
                var titleAttr = node.GetAttributeValue("title", "");
                
                var imgText = !string.IsNullOrWhiteSpace(alt) ? alt : titleAttr;
                var cleanedImgText = HtmlEntity.DeEntitize(imgText).Trim();

                if (!string.IsNullOrEmpty(cleanedImgText) || !string.IsNullOrEmpty(src))
                {
                    _blocks.Add(new ImageBlock
                    {
                        Url = ResolveUrl(src),
                        AltText = cleanedImgText
                    });
                }
                break;

            case "b":
            case "strong":
            case "i":
            case "em":
            case "a":
            case "span":
            case "time":
            case "font":
            case "button":
            case "shreddit-post":
            case "faceplate-screen-reader-content":
                // Inline and metadata-heavy custom elements
                var style = node.GetAttributeValue("style", "");
                var linkUrl = tagName == "a" ? node.GetAttributeValue("href", "") : null;
                var resolvedLink = !string.IsNullOrEmpty(linkUrl) ? ResolveUrl(linkUrl) : null;
                
                var teaserName = node.GetAttributeValue("data-teaser-name", "");
                var elementTitle = node.GetAttributeValue("title", "");
                
                // Reddit specific
                var author = node.GetAttributeValue("author", "");
                var score = node.GetAttributeValue("score", "");
                var subreddit = node.GetAttributeValue("subreddit-prefixed-name", "");

                bool forceBlock = style.Contains("top:", StringComparison.OrdinalIgnoreCase) || 
                                 style.Contains("left:", StringComparison.OrdinalIgnoreCase) ||
                                 style.Contains("position:absolute", StringComparison.OrdinalIgnoreCase) ||
                                 tagName == "shreddit-post";

                if (forceBlock) FlushSegments();
                
                if (!string.IsNullOrWhiteSpace(teaserName)) AddMetadataSegment(teaserName, "");
                if (!string.IsNullOrWhiteSpace(subreddit)) AddMetadataSegment(subreddit, "📌 ");
                if (!string.IsNullOrWhiteSpace(author)) AddMetadataSegment(author, "👤 ");
                if (!string.IsNullOrWhiteSpace(score)) AddMetadataSegment(score, "⭐ Score: ");
                if (!string.IsNullOrWhiteSpace(elementTitle) && tagName != "a") AddMetadataSegment(elementTitle, "");

                if (node.ChildNodes.Any(c => IsBlockElement(c.Name)))
                {
                    foreach (var child in node.ChildNodes) ProcessRecursive(child);
                }
                else
                {
                    var startIdx = _currentSegments.Count;
                    foreach (var child in node.ChildNodes) ProcessRecursive(child);
                    var endIdx = _currentSegments.Count;

                    for (int i = startIdx; i < endIdx; i++)
                    {
                        if (tagName == "b" || tagName == "strong") _currentSegments[i].IsBold = true;
                        if (tagName == "i" || tagName == "em") _currentSegments[i].IsItalic = true;
                        if (resolvedLink != null) _currentSegments[i].LinkUrl = resolvedLink;
                    }
                }

                if (forceBlock) FlushSegments();
                break;

            case "script":
            case "style":
            case "input":
            case "select":
            case "textarea":
            case "head":
            case "meta":
            case "link":
                break;

            default:
                foreach (var child in node.ChildNodes) ProcessRecursive(child);
                break;
        }
    }

    private void AddMetadataSegment(string content, string prefix)
    {
        var text = HtmlEntity.DeEntitize(content).Trim();
        if (!string.IsNullOrWhiteSpace(text))
        {
            _currentSegments.Add(new TextSegment { Text = prefix + text, IsBold = true });
            _currentSegments.Add(new TextSegment { IsLineBreak = true });
        }
    }

    private bool IsBlockElement(string tagName)
    {
        string[] blocks = { "p", "div", "h1", "h2", "h3", "h4", "h5", "h6", "ul", "ol", "li", "table", "tr", "section", "article", "img", "br", "hr", "main", "aside" };
        return blocks.Contains(tagName.ToLowerInvariant());
    }

    private void FlushSegments()
    {
        if (_currentSegments.Any(s => !string.IsNullOrWhiteSpace(s.Text) || s.IsLineBreak))
        {
            var cleaned = _currentSegments.ToList();
            while (cleaned.Count > 0 && string.IsNullOrWhiteSpace(cleaned[0].Text) && !cleaned[0].IsLineBreak) cleaned.RemoveAt(0);
            while (cleaned.Count > 0 && string.IsNullOrWhiteSpace(cleaned[^1].Text) && !cleaned[^1].IsLineBreak) cleaned.RemoveAt(cleaned.Count - 1);

            if (cleaned.Any())
            {
                _blocks.Add(new ParagraphBlock { Segments = cleaned });
            }
        }
        _currentSegments = new List<TextSegment>();
    }

    private string ResolveUrl(string url)
    {
        if (string.IsNullOrEmpty(url)) return url;
        if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return url;
        if (string.IsNullOrEmpty(_baseUrl)) return url;

        try
        {
            if (Uri.TryCreate(new Uri(_baseUrl), url, out var resolved))
            {
                return resolved.ToString();
            }
        }
        catch { }
        return url;
    }

    public IEnumerable<View> BuildViews(List<HtmlContentBlock> blocks)
    {
        foreach (var block in blocks)
        {
            View? view = null;
            switch (block)
            {
                case HeaderBlock h:
                    view = new Label
                    {
                        Text = h.Text,
                        FontSize = h.Level == 1 ? 22 : h.Level == 2 ? 18 : 16,
                        FontAttributes = FontAttributes.Bold,
                        Margin = new Thickness(0, 12, 0, 4),
                        TextColor = Color.FromArgb("#111827")
                    };
                    break;

                case ParagraphBlock p:
                    var formatted = new FormattedString();
                    foreach (var seg in p.Segments)
                    {
                        if (seg.IsLineBreak)
                        {
                            formatted.Spans.Add(new Span { Text = "\n" });
                        }
                        else
                        {
                            var span = new Span
                            {
                                Text = seg.Text,
                                FontSize = 14,
                                FontAttributes = (seg.IsBold ? FontAttributes.Bold : FontAttributes.None) |
                                               (seg.IsItalic ? FontAttributes.Italic : FontAttributes.None),
                                TextColor = Color.FromArgb("#374151")
                            };

                            if (!string.IsNullOrEmpty(seg.LinkUrl))
                            {
                                span.TextColor = Color.FromArgb("#4F46E5");
                                span.TextDecorations = TextDecorations.Underline;
                                var tap = new TapGestureRecognizer();
                                tap.Tapped += async (s, e) => 
                                {
                                    try { await Browser.Default.OpenAsync(seg.LinkUrl, BrowserLaunchMode.SystemPreferred); }
                                    catch { }
                                };
                                span.GestureRecognizers.Add(tap);
                            }
                            formatted.Spans.Add(span);
                        }
                    }
                    if (formatted.Spans.Any())
                    {
                        view = new Label { FormattedText = formatted, Margin = new Thickness(0, 0, 0, 8), LineBreakMode = LineBreakMode.WordWrap };
                    }
                    break;

                case ListBlock l:
                    var listStack = new VerticalStackLayout { Margin = new Thickness(12, 4, 0, 12), Spacing = 4 };
                    int i = 1;
                    foreach (var item in l.Items)
                    {
                        var itemLabel = new Label
                        {
                            Text = $"{(l.IsOrdered ? $"{i++}." : "•")} {item}",
                            FontSize = 14,
                            TextColor = Color.FromArgb("#374151")
                        };
                        listStack.Children.Add(itemLabel);
                    }
                    view = listStack;
                    break;

                case ImageBlock img:
                    var displayText = !string.IsNullOrWhiteSpace(img.AltText) 
                        ? img.AltText 
                        : "Bild ohne Beschreibung";

                    view = new Frame
                    {
                        BackgroundColor = Color.FromArgb("#F9FAFB"),
                        BorderColor = Color.FromArgb("#E5E7EB"),
                        Padding = new Thickness(10, 5),
                        Margin = new Thickness(0, 4, 0, 12),
                        HasShadow = false,
                        CornerRadius = 4,
                        Content = new Label
                        {
                            Text = $"📷 {displayText}",
                            FontSize = 12,
                            FontAttributes = FontAttributes.Italic,
                            TextColor = Color.FromArgb("#6B7280"),
                            LineBreakMode = LineBreakMode.WordWrap
                        }
                    };
                    break;

                case DividerBlock:
                    view = new BoxView
                    {
                        HeightRequest = 1,
                        BackgroundColor = Color.FromArgb("#E5E7EB"),
                        Margin = new Thickness(0, 12)
                    };
                    break;
            }
            if (view != null) yield return view;
        }
    }

    public List<HtmlContentBlock> DeserializeBlocks(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<HtmlContentBlock>();

        try
        {
            var rawBlocks = JsonSerializer.Deserialize<List<JsonElement>>(json, JsonOptions);
            var blocks = new List<HtmlContentBlock>();

            foreach (var element in rawBlocks ?? Enumerable.Empty<JsonElement>())
            {
                if (!element.TryGetProperty("Type", out var typeProp)) continue;
                var type = typeProp.GetString();
                
                HtmlContentBlock? block = type switch
                {
                    "paragraph" => JsonSerializer.Deserialize<ParagraphBlock>(element.GetRawText(), JsonOptions),
                    "header" => JsonSerializer.Deserialize<HeaderBlock>(element.GetRawText(), JsonOptions),
                    "list" => JsonSerializer.Deserialize<ListBlock>(element.GetRawText(), JsonOptions),
                    "image" => JsonSerializer.Deserialize<ImageBlock>(element.GetRawText(), JsonOptions),
                    "divider" => new DividerBlock(),
                    _ => null
                };

                if (block != null) blocks.Add(block);
            }

            return blocks;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HtmlViewBuilderService] Deserialize error: {ex.Message}");
            return new List<HtmlContentBlock>();
        }
    }
}
