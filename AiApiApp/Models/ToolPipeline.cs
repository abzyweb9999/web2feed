using System.Text.Json;

namespace AiApiApp.Models;

/// <summary>
/// Represents a single tool call within an extraction pipeline.
/// </summary>
public class ToolCall
{
    /// <summary>The name of the tool (e.g., "css_selector", "change_detector").</summary>
    public string Tool { get; set; } = string.Empty;

    /// <summary>Tool-specific parameters as a raw JSON element.</summary>
    public JsonElement Parameters { get; set; }
}

/// <summary>
/// Represents the full tool-based extraction pipeline.
/// </summary>
public class ExtractionPipeline
{
    public List<ToolCall> Pipeline { get; set; } = new();
    public int Confidence { get; set; }
    public string Note { get; set; } = string.Empty;
    public bool CanProcess { get; set; }
}

/// <summary>
/// Parameters for the 'css_selector' tool.
/// </summary>
public class CssSelectorParams
{
    public string Container { get; set; } = string.Empty;
    public Dictionary<string, FieldSpec> Fields { get; set; } = new();
}

/// <summary>
/// Specification for a single field extraction within a CSS container.
/// </summary>
public class FieldSpec
{
    public string Selector { get; set; } = string.Empty;
    public string? Attribute { get; set; } // null = inner text
}

/// <summary>
/// Parameters for the 'change_detector' tool.
/// </summary>
public class ChangeDetectorParams
{
    public string Mode { get; set; } = "hash"; // "hash" or "content"
    public string ScopeSelector { get; set; } = "body";
}
