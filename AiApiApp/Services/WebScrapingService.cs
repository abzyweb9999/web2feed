using AiApiApp.Models;

namespace AiApiApp.Services;

/// <summary>
/// Stub for the web-scraping service.
/// Phase 3 will fill in the real HtmlAgilityPack implementation.
/// </summary>
public interface IWebScrapingService
{
    /// <summary>Fetches the raw HTML content of a URL.</summary>
    Task<string> FetchHtmlAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies the extraction rules (CSS selectors / XPath) stored in a workflow
    /// to a raw HTML string and returns a list of raw result data dictionaries.
    /// </summary>
    Task<List<Dictionary<string, string>>> ApplyRulesAsync(
        string html,
        ExtractionWorkflow workflow,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Stub implementation — returns empty results until Phase 3 is built.
/// Replace with HtmlAgilityPack logic in Phase 3.
/// </summary>
public class WebScrapingService(IHttpClientFactory httpClientFactory) : IWebScrapingService
{
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;

    /// <inheritdoc/>
    public async Task<string> FetchHtmlAsync(string url, CancellationToken cancellationToken = default)
    {
        using var client = _httpClientFactory.CreateClient("scraper");
        client.Timeout = TimeSpan.FromSeconds(30);
        var response = await client.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public Task<List<Dictionary<string, string>>> ApplyRulesAsync(
        string html,
        ExtractionWorkflow workflow,
        CancellationToken cancellationToken = default)
    {
        // TODO (Phase 3): Parse ExtractionWorkflow.ExtractionRules JSON
        // and apply CSS selectors / XPath via HtmlAgilityPack.
        return Task.FromResult(new List<Dictionary<string, string>>());
    }
}
