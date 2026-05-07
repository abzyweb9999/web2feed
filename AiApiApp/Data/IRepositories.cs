using AiApiApp.Models;

namespace AiApiApp.Data;

/// <summary>
/// Generic repository contract — every entity repository implements this.
/// </summary>
public interface IRepository<T> where T : class
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(int id);
    Task<int> AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(int id);
}

/// <summary>Repository contract for ExtractionRequest entities.</summary>
public interface IRequestRepository : IRepository<ExtractionRequest>
{
    /// <summary>Returns only active requests.</summary>
    Task<List<ExtractionRequest>> GetActiveAsync();
}

/// <summary>Repository contract for ExtractionResult entities.</summary>
public interface IResultRepository : IRepository<ExtractionResult>
{
    /// <summary>Returns all results belonging to a specific request.</summary>
    Task<List<ExtractionResult>> GetByRequestIdAsync(int requestId);

    /// <summary>Returns unread results in newest-first order.</summary>
    Task<List<ExtractionResult>> GetUnreadAsync();
}

/// <summary>Repository contract for ExtractionWorkflow entities.</summary>
public interface IWorkflowRepository : IRepository<ExtractionWorkflow>
{
    /// <summary>Returns the active workflow for a given request, or null if none.</summary>
    Task<ExtractionWorkflow?> GetActiveByRequestIdAsync(int requestId);
}

/// <summary>Repository contract for ExecutionLog entities.</summary>
public interface ILogRepository : IRepository<ExecutionLog>
{
    /// <summary>Returns all logs belonging to a specific request.</summary>
    Task<List<ExecutionLog>> GetByRequestIdAsync(int requestId);
}
