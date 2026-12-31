using System;
using SQLite;

namespace AiApiApp.Models;

/// <summary>
/// Represents a single result from an extraction execution
/// Each time an extraction runs, it creates ExtractionResult entries
/// </summary>
public class ExtractionResult
{
    /// <summary>
    /// Primary key - unique identifier
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>
    /// Foreign key - links to ExtractionRequest
    /// </summary>
    public int RequestId { get; set; }

    /// <summary>
    /// The extracted data in JSON format
    /// Structure varies based on what was extracted
    /// Can contain: title, date, content, link, author, category, etc.
    /// </summary>
    public string ExtractedData { get; set; } = "{}";

    /// <summary>
    /// Structured extracted data - typed version
    /// Contains the main fields user cares about
    /// </summary>
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Content { get; set; }
    public string? Link { get; set; }
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Structured representation of the content (JSON-serialized List of HtmlContentBlock)
    /// Used for rich-text rendering in the UI
    /// </summary>
    public string? StructuredContent { get; set; }

    /// <summary>
    /// HTML snapshot of the website at extraction time (for debugging)
    /// Can be used to understand what the extraction engine saw
    /// Optional to save space
    /// </summary>
    public string? RawHtmlSnapshot { get; set; }

    /// <summary>
    /// Cleaned, newline-preserving text snapshot used for change-detection diffs.
    /// Kept separate from Content (which stores the human-readable diff on CHANGE_DETECTED rows).
    /// </summary>
    public string? ComparisonSnapshot { get; set; }

    /// <summary>
    /// When this result was extracted
    /// </summary>
    public DateTime ExtractedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Whether user has marked this as a new/unread item
    /// </summary>
    public bool IsNew { get; set; } = true;

    /// <summary>
    /// Whether user has marked this as a favorite
    /// </summary>
    public bool IsFavorited { get; set; } = false;

    /// <summary>
    /// Whether user has read/viewed this result
    /// </summary>
    public bool IsRead { get; set; } = false;

    /// <summary>
    /// Confidence score of the extraction (0-100)
    /// How confident the AI was that this extraction is correct
    /// </summary>
    public int ConfidenceScore { get; set; } = 100;

    /// <summary>
    /// Whether this result is a duplicate of a previous result
    /// Used to avoid showing same content multiple times
    /// </summary>
    public bool IsDuplicate { get; set; } = false;

    /// <summary>
    /// If this is a duplicate, which result ID is it a duplicate of?
    /// </summary>
    public int? DuplicateOfId { get; set; }

    /// <summary>
    /// Tags or categories for this result (comma-separated)
    /// Can be extracted automatically or added by user
    /// </summary>
    public string? Tags { get; set; }

    /// <summary>
    /// Notes added by the user about this result
    /// </summary>
    public string? UserNotes { get; set; }

    /// <summary>
    /// Type of result (e.g., "AI_EXTRACTED", "CHANGE_DETECTED")
    /// Distinguishes results from different request types
    /// </summary>
    public string? ResultType { get; set; }
}
