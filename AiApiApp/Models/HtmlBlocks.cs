using System.Collections.Generic;
using Microsoft.Maui.Controls;

namespace AiApiApp.Models;

/// <summary>
/// Base class for all structured content blocks extracted from HTML.
/// These are used to represent the document structure in a platform-agnostic way.
/// </summary>
public abstract class HtmlContentBlock
{
    public string Type { get; set; } = string.Empty;
}

/// <summary>
/// Represents a paragraph of text, potentially with formatted spans.
/// </summary>
public class ParagraphBlock : HtmlContentBlock
{
    public ParagraphBlock() => Type = "paragraph";
    
    /// <summary>
    /// The formatted text containing spans for bold, italic, links, etc.
    /// Serialized as a list of text segments with formatting info.
    /// </summary>
    public List<TextSegment> Segments { get; set; } = new();
}

/// <summary>
/// Represents a header (h1, h2, h3).
/// </summary>
public class HeaderBlock : HtmlContentBlock
{
    public HeaderBlock() => Type = "header";
    
    public string Text { get; set; } = string.Empty;
    public int Level { get; set; } = 1; // 1, 2, or 3
}

/// <summary>
/// Represents a bulleted or numbered list.
/// </summary>
public class ListBlock : HtmlContentBlock
{
    public ListBlock() => Type = "list";
    
    public List<string> Items { get; set; } = new();
    public bool IsOrdered { get; set; } = false;
}

/// <summary>
/// Represents an image (represented by its ALT text in the UI).
/// </summary>
public class ImageBlock : HtmlContentBlock
{
    public ImageBlock() => Type = "image";
    
    public string Url { get; set; } = string.Empty;
    public string? AltText { get; set; }
}

/// <summary>
/// Represents a horizontal divider line.
/// </summary>
public class DividerBlock : HtmlContentBlock
{
    public DividerBlock() => Type = "divider";
}

/// <summary>
/// Represents a segment of text within a paragraph with specific formatting.
/// </summary>
public class TextSegment
{
    public string Text { get; set; } = string.Empty;
    public bool IsBold { get; set; }
    public bool IsItalic { get; set; }
    public string? LinkUrl { get; set; }
    public bool IsLineBreak { get; set; }
}
