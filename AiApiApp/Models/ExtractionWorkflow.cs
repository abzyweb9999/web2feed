using System;
using SQLite;

namespace AiApiApp.Models;

/// <summary>
/// Represents AI-generated extraction rules for a request
/// This is created by Gemini AI and updated on failure/recovery
/// </summary>
public class ExtractionWorkflow
{
    /// <summary>
    /// Primary key - unique identifier
    /// </summary>
    [PrimaryKey]
    public int Id { get; set; }

    /// <summary>
    /// Foreign key - links to ExtractionRequest
    /// </summary>
    public int RequestId { get; set; }

    /// <summary>
    /// The extraction rules in JSON format
    /// Contains CSS selectors, XPath, regex patterns, and transformation rules
    /// Example:
    /// {
    ///   "extraction_rules": [
    ///     {
    ///       "type": "css_selector",
    ///       "selector": ".news-item",
    ///       "fields": {
    ///         "title": "h3.title",
    ///         "date": "span.date",
    ///         "content": "div.content"
    ///       }
    ///     }
    ///   ]
    /// }
    /// </summary>
    public string ExtractionRules { get; set; } = "{}";

    /// <summary>
    /// Version number of this workflow (incremented on updates)
    /// </summary>
    public int Version { get; set; } = 1;

    /// <summary>
    /// The AI model response that was used to generate these rules
    /// Stored for debugging and audit purposes
    /// </summary>
    public string? AiResponse { get; set; }

    /// <summary>
    /// Error message if the last extraction with these rules failed
    /// Used by the AI to update rules for error recovery
    /// </summary>
    public string? LastErrorInfo { get; set; }

    /// <summary>
    /// When this workflow was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this workflow was last updated (e.g., by error recovery)
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Confidence score of the extraction rules (0-100)
    /// Based on AI's confidence in the generated rules
    /// </summary>
    public int ConfidenceScore { get; set; } = 80;

    /// <summary>
    /// Whether this workflow is currently active/in use
    /// </summary>
    public bool IsActive { get; set; } = true;
}
