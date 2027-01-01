using System.Globalization;
using System.Text;
using System.Xml.Linq;
using AiApiApp.Models;
using Microsoft.Extensions.Logging;

namespace AiApiApp.Services;

/// <summary>
/// Generates valid RSS 2.0 XML feeds locally (zero extra NuGet packages)
/// and exports them to the app cache for sharing via the OS share sheet.
/// </summary>
public interface IRssExportService
{
    string BuildRssXml(
        IEnumerable<ExtractionResult> results,
        string channelTitle,
        string channelLink,
        string channelDescription,
        IReadOnlyDictionary<int, ExtractionRequest>? requestsById = null);

    Task<string> ExportAllAsync(CancellationToken cancellationToken = default);
    Task<string> ExportRequestAsync(int requestId, CancellationToken cancellationToken = default);
    Task<(bool Shared, string FilePath)> ShareRssFileAsync(string filePath, string title);
}

public class RssExportService(
    IDatabaseService db,
    ILogger<RssExportService> logger) : IRssExportService
{
    private const string FallbackLink = "https://web2feed.mobilies.at";
    private readonly IDatabaseService _db = db;
    private readonly ILogger<RssExportService> _logger = logger;

    /// <inheritdoc/>
    public string BuildRssXml(
        IEnumerable<ExtractionResult> results,
        string channelTitle,
        string channelLink,
        string channelDescription,
        IReadOnlyDictionary<int, ExtractionRequest>? requestsById = null)
    {
        var safeChannelLink = EnsureAbsoluteHttpUrl(channelLink, null, FallbackLink);
        var ordered = results
            .Where(r => !r.IsDuplicate)
            .OrderByDescending(r => r.ExtractedAt)
            .ToList();

        var channel = new XElement("channel",
            new XElement("title", SanitizeXml(channelTitle)),
            new XElement("link", safeChannelLink),
            new XElement("description", SanitizeXml(channelDescription)),
            new XElement("lastBuildDate", DateTime.UtcNow.ToString("R", CultureInfo.InvariantCulture)),
            new XElement("generator", "Web2Feed"));

        foreach (var result in ordered)
        {
            string? sourceUrl = null;
            if (requestsById != null && requestsById.TryGetValue(result.RequestId, out var req))
                sourceUrl = req.WebsiteUrl;

            var itemLink = EnsureAbsoluteHttpUrl(result.Link, sourceUrl, safeChannelLink);
            var itemTitle = BuildItemTitle(result, sourceUrl, itemLink);
            var descriptionText = BuildItemDescription(result);
            var pubDate = ToUtc(result.ExtractedAt).ToString("R", CultureInfo.InvariantCulture);

            channel.Add(new XElement("item",
                new XElement("title", SanitizeXml(itemTitle)),
                new XElement("link", itemLink),
                new XElement("guid",
                    new XAttribute("isPermaLink", "false"),
                    $"web2feed-{result.RequestId}-{result.Id}"),
                new XElement("pubDate", pubDate),
                new XElement("description", new XCData(SanitizeXml(descriptionText)))));
        }

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement("rss",
                new XAttribute("version", "2.0"),
                channel));

        using var writer = new Utf8StringWriter();
        doc.Save(writer, SaveOptions.None);
        return writer.ToString();
    }

    /// <inheritdoc/>
    public async Task<string> ExportAllAsync(CancellationToken cancellationToken = default)
    {
        var requests = await _db.Requests.GetAllAsync();
        var requestMap = requests.ToDictionary(r => r.Id);
        var results = await _db.Results.GetAllAsync();

        var xml = BuildRssXml(
            results,
            channelTitle: "Web2Feed — All Sources",
            channelLink: FallbackLink,
            channelDescription: "Locally exported RSS 2.0 feed of all Web2Feed extractions.",
            requestsById: requestMap);

        var filePath = Path.Combine(FileSystem.CacheDirectory, "web2feed-all.xml");
        await File.WriteAllTextAsync(filePath, xml, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);
        _logger.LogInformation("Exported combined RSS 2.0 feed ({Count} items) to {FilePath}",
            results.Count(r => !r.IsDuplicate), filePath);
        return filePath;
    }

    /// <inheritdoc/>
    public async Task<string> ExportRequestAsync(int requestId, CancellationToken cancellationToken = default)
    {
        var request = await _db.Requests.GetByIdAsync(requestId)
            ?? throw new InvalidOperationException($"Source request #{requestId} not found.");

        var results = await _db.Results.GetByRequestIdAsync(requestId);
        var host = Uri.TryCreate(request.WebsiteUrl, UriKind.Absolute, out var uri)
            ? uri.Host
            : request.WebsiteUrl;

        var xml = BuildRssXml(
            results,
            channelTitle: $"Web2Feed — {host}",
            channelLink: request.WebsiteUrl,
            channelDescription: string.IsNullOrWhiteSpace(request.Description)
                ? $"Extracted updates from {request.WebsiteUrl}"
                : request.Description,
            requestsById: new Dictionary<int, ExtractionRequest> { [request.Id] = request });

        var filePath = Path.Combine(FileSystem.CacheDirectory, $"web2feed-{requestId}.xml");
        await File.WriteAllTextAsync(filePath, xml, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);
        _logger.LogInformation("Exported RSS 2.0 feed for Request {RequestId} ({Count} items) to {FilePath}",
            requestId, results.Count(r => !r.IsDuplicate), filePath);
        return filePath;
    }

    /// <inheritdoc/>
    public async Task<(bool Shared, string FilePath)> ShareRssFileAsync(string filePath, string title)
    {
        try
        {
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = title,
                File = new ShareFile(filePath, "application/rss+xml")
            });
            return (true, filePath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "OS share sheet unavailable; RSS file saved at {FilePath}", filePath);
            return (false, filePath);
        }
    }

    private static string BuildItemTitle(ExtractionResult result, string? sourceUrl, string itemLink)
    {
        if (!string.IsNullOrWhiteSpace(result.Title))
            return result.Title.Trim();

        if (!string.IsNullOrWhiteSpace(result.Description))
        {
            var collapsed = System.Text.RegularExpressions.Regex.Replace(result.Description.Trim(), @"\s+", " ");
            return collapsed.Length > 80 ? collapsed[..77].TrimEnd() + "…" : collapsed;
        }

        if (Uri.TryCreate(sourceUrl ?? itemLink, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host))
            return uri.Host;

        return "Web2Feed Update";
    }

    private static string BuildItemDescription(ExtractionResult result)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(result.Description))
            parts.Add(result.Description.Trim());

        if (!string.IsNullOrWhiteSpace(result.Content) &&
            !string.Equals(result.Description?.Trim(), result.Content.Trim(), StringComparison.Ordinal))
        {
            var content = result.Content.Trim();
            if (content.Length > 2000)
                content = content[..2000] + "...";
            parts.Add(content);
        }

        return parts.Count > 0 ? string.Join("\n\n", parts) : (result.Title ?? string.Empty);
    }

    private static string EnsureAbsoluteHttpUrl(string? candidate, string? baseUrl, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(candidate))
        {
            if (Uri.TryCreate(candidate.Trim(), UriKind.Absolute, out var abs) &&
                (abs.Scheme == Uri.UriSchemeHttp || abs.Scheme == Uri.UriSchemeHttps))
            {
                return abs.ToString();
            }

            if (!string.IsNullOrWhiteSpace(baseUrl) &&
                Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri) &&
                Uri.TryCreate(baseUri, candidate.Trim(), out var resolved) &&
                (resolved.Scheme == Uri.UriSchemeHttp || resolved.Scheme == Uri.UriSchemeHttps))
            {
                return resolved.ToString();
            }
        }

        if (!string.IsNullOrWhiteSpace(baseUrl) &&
            Uri.TryCreate(baseUrl, UriKind.Absolute, out var validBase) &&
            (validBase.Scheme == Uri.UriSchemeHttp || validBase.Scheme == Uri.UriSchemeHttps))
        {
            return validBase.ToString();
        }

        return fallback;
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static string SanitizeXml(string? input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;

        var sb = new StringBuilder(input.Length);
        foreach (char ch in input)
        {
            bool valid = ch == 0x9 || ch == 0xA || ch == 0xD || (ch >= 0x20 && ch <= 0xD7FF) || (ch >= 0xE000 && ch <= 0xFFFD);
            if (valid) sb.Append(ch);
        }
        // Prevent premature CDATA termination sequence
        return sb.ToString().Replace("]]>", "]]&gt;", StringComparison.Ordinal);
    }

    private sealed class Utf8StringWriter : StringWriter
    {
        public override Encoding Encoding => Encoding.UTF8;
    }
}
