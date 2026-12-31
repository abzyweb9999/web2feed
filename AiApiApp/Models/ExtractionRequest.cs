using System;
using SQLite;

namespace AiApiApp.Models;

/// <summary>
/// Represents a user's extraction request configuration
/// This is created when user wants to extract data from a website
/// </summary>
public class ExtractionRequest
{
    /// <summary>
    /// Primary key - unique identifier
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>
    /// The website URL to monitor
    /// </summary>
    public string WebsiteUrl { get; set; } = string.Empty;

    /// <summary>
    /// User's description of what they want to extract
    /// e.g., "I want new news entries with dates and titles"
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Schedule expression (cron or simple format)
    /// e.g., "0 * * * *" for hourly, "daily", "weekly", etc.
    /// </summary>
    public string Schedule { get; set; } = "daily";

    /// <summary>
    /// When this request was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this request was last modified
    /// </summary>
    public DateTime LastModified { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the extraction last ran
    /// </summary>
    public DateTime? LastRun { get; set; }

    /// <summary>
    /// When the extraction last completed with status SUCCESS.
    /// Used for scheduling so failed jobs retry promptly instead of waiting a full interval.
    /// </summary>
    public DateTime? LastSuccessRun { get; set; }

    /// <summary>
    /// Persistent counter for consecutive failed auto-recovery attempts.
    /// Reset on successful extraction or manual edit/save.
    /// </summary>
    public int RecoveryFailCount { get; set; } = 0;

    /// <summary>
    /// Whether this request is currently active/enabled
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Notes or additional context about this request
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Type of extraction request: AI-assisted or change detection
    /// </summary>
    public RequestType Type { get; set; } = RequestType.AIAssistedExtraction;

    /// <summary>
    /// Optional CSS selector for scoping (currently unused, reserved for future scope-filtering in change detection)
    /// </summary>
    public string? CssSelector { get; set; }
}
