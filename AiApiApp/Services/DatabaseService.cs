using AiApiApp.Data;

namespace AiApiApp.Services;

/// <summary>
/// Aggregates all repositories under one interface so ViewModels only take
/// a single IDatabaseService dependency instead of four separate repositories.
/// </summary>
public interface IDatabaseService
{
    IRequestRepository Requests { get; }
    IResultRepository Results { get; }
    IWorkflowRepository Workflows { get; }
    ILogRepository Logs { get; }

    /// <summary>Initialises the database (create tables etc.). Call once on startup.</summary>
    Task InitialiseAsync();
}

/// <summary>Concrete implementation wired up via DI.</summary>
public class DatabaseService(
    AppDatabase database,
    IRequestRepository requests,
    IResultRepository results,
    IWorkflowRepository workflows,
    ILogRepository logs) : IDatabaseService
{
    private readonly AppDatabase _database = database;

    public IRequestRepository Requests { get; } = requests;
    public IResultRepository Results { get; } = results;
    public IWorkflowRepository Workflows { get; } = workflows;
    public ILogRepository Logs { get; } = logs;

    /// <inheritdoc/>
    public Task InitialiseAsync() => _database.InitialiseAsync();
}
