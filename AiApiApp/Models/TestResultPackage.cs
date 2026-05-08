using System.Collections.Generic;

namespace AiApiApp.Models;

/// <summary>
/// Contains the results of a trial extraction run that hasn't been persisted yet.
/// </summary>
public class TestResultPackage
{
    public ExtractionRequest Request { get; set; } = null!;
    public ExtractionWorkflow Workflow { get; set; } = null!;
    public List<Dictionary<string, string>> Results { get; set; } = new();
    public ExecutionLog Log { get; set; } = null!;
    public List<string> Trace { get; set; } = new();
}
