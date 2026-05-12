using SQLite;
using AiApiApp.Models;

namespace AiApiApp.Data;

// ─────────────────────────────────────────────────────────────────────────────
// Base repository — generic SQLite CRUD, shared by all concrete repos
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Generic sqlite-net-pcl repository providing standard CRUD operations.
/// Concrete repositories inherit from this and add domain-specific queries.
/// </summary>
public abstract class BaseRepository<T>(AppDatabase db) : IRepository<T>
    where T : class, new()
{
    protected readonly SQLiteAsyncConnection _conn = db.Connection;

    public Task<List<T>> GetAllAsync() => _conn.Table<T>().ToListAsync();

    public async Task<T?> GetByIdAsync(int id)
    {
        System.Diagnostics.Debug.WriteLine($"[BaseRepository.GetByIdAsync] Looking up {typeof(T).Name} with id={id}");
        var result = await _conn.FindAsync<T>(id);
        if (result != null)
        {
            System.Diagnostics.Debug.WriteLine($"[BaseRepository.GetByIdAsync] Found {typeof(T).Name}: {result}");
        }
        else
        {
            System.Diagnostics.Debug.WriteLine($"[BaseRepository.GetByIdAsync] No {typeof(T).Name} found with id={id}");
        }
        return result;
    }

    public async Task<int> AddAsync(T entity)
    {
        await _conn.InsertAsync(entity);
        // sqlite-net sets the PK on the object after insert; cast to retrieve it
        return (int)(_conn.ExecuteScalarAsync<long>("SELECT last_insert_rowid()").Result);
    }

    public Task UpdateAsync(T entity) => _conn.UpdateAsync(entity);

    public Task DeleteAsync(int id) => _conn.DeleteAsync<T>(id);
}

// ─────────────────────────────────────────────────────────────────────────────
// Concrete repositories
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Repository for ExtractionRequest — adds active-only query.</summary>
public class RequestRepository(AppDatabase db)
    : BaseRepository<ExtractionRequest>(db), IRequestRepository
{
    public Task<List<ExtractionRequest>> GetActiveAsync() =>
        _conn.Table<ExtractionRequest>()
             .Where(r => r.IsActive)
             .ToListAsync();
}

/// <summary>Repository for ExtractionResult — adds per-request and unread queries.</summary>
public class ResultRepository(AppDatabase db)
    : BaseRepository<ExtractionResult>(db), IResultRepository
{
    public Task<List<ExtractionResult>> GetByRequestIdAsync(int requestId) =>
        _conn.Table<ExtractionResult>()
             .Where(r => r.RequestId == requestId)
             .ToListAsync();

    public Task<List<ExtractionResult>> GetUnreadAsync() =>
        _conn.Table<ExtractionResult>()
             .Where(r => !r.IsRead)
             .ToListAsync();
}

/// <summary>Repository for ExtractionWorkflow — adds active-workflow lookup.</summary>
public class WorkflowRepository(AppDatabase db)
    : BaseRepository<ExtractionWorkflow>(db), IWorkflowRepository
{
    public async Task<ExtractionWorkflow?> GetActiveByRequestIdAsync(int requestId)
    {
        var workflows = await _conn.Table<ExtractionWorkflow>()
                                   .Where(w => w.RequestId == requestId && w.IsActive)
                                   .ToListAsync();
        // Return the highest version active workflow
        return workflows.OrderByDescending(w => w.Version).FirstOrDefault();
    }
}

/// <summary>Repository for ExecutionLog — adds per-request log query.</summary>
public class LogRepository(AppDatabase db)
    : BaseRepository<ExecutionLog>(db), ILogRepository
{
    public Task<List<ExecutionLog>> GetByRequestIdAsync(int requestId) =>
        _conn.Table<ExecutionLog>()
             .Where(l => l.RequestId == requestId)
             .ToListAsync();
}
