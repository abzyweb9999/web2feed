using System;
using SQLite;

namespace AiApiApp.Models;

/// <summary>
/// Represents the execution history of an extraction request
/// Each time an extraction runs (scheduled or manual), an ExecutionLog entry is created
/// Used for debugging, monitoring, and error recovery
/// </summary>
public class ExecutionLog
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
    /// Status of this execution: SUCCESS, FAILED, PARTIAL
    /// SUCCESS: All results extracted successfully
    /// FAILED: Extraction failed completely
    /// PARTIAL: Some results extracted, some failed
    /// </summary>
    public string Status { get; set; } = "SUCCESS";

    /// <summary>
    /// If execution failed, the error message/exception details
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Stack trace if an exception occurred
    /// Useful for debugging extraction failures
    /// </summary>
    public string? ErrorStackTrace { get; set; }

    /// <summary>
    /// When the extraction started
    /// </summary>
    public DateTime StartTime { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the extraction finished
    /// </summary>
    public DateTime EndTime { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Duration of the execution in milliseconds
    /// </summary>
    public long DurationMs => (long)(EndTime - StartTime).TotalMilliseconds;

    /// <summary>
    /// How many results were extracted in this execution
    /// </summary>
    public int ResultsCount { get; set; } = 0;

    /// <summary>
    /// How many new/unique results were found
    /// (vs duplicates of previous extractions)
    /// </summary>
    public int NewResultsCount { get; set; } = 0;

    /// <summary>
    /// Whether this was an automatic/scheduled execution or manual trigger
    /// </summary>
    public bool IsScheduled { get; set; } = true;

    /// <summary>
    /// The extraction workflow version used for this execution
    /// Useful to track which version of rules was used
    /// </summary>
    public int WorkflowVersion { get; set; } = 1;

    /// <summary>
    /// Number of retry attempts made for this execution
    /// If extraction failed and was retried via error recovery
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// Whether error recovery was triggered for this execution
    /// i.e., whether Gemini was asked to update the extraction rules
    /// </summary>
    public bool ErrorRecoveryTriggered { get; set; } = false;

    /// <summary>
    /// Notes about this execution
    /// Can include custom information about what happened
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Response size (HTML content fetched)
    /// Used to track bandwidth and potential performance issues
    /// </summary>
    public long? ResponseSizeBytes { get; set; }

    /// <summary>
    /// HTTP status code if applicable
    /// </summary>
    public int? HttpStatusCode { get; set; }

    /// <summary>
    /// Hash of the content scoped by the change detector tool.
    /// Used to avoid redundant extraction if nothing changed.
    /// </summary>
    public string? ContentHash { get; set; }

    /// <summary>
    /// The name of the tool that failed (if any).
    /// </summary>
    public string? FailedTool { get; set; }

    /// <summary>
    /// The index of the tool in the pipeline that failed (0-based).
    /// </summary>
    public int? FailedStepIndex { get; set; }
}
