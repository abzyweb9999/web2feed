using SQLite;
using AiApiApp.Models;

namespace AiApiApp.Data;

/// <summary>
/// Manages the single SQLite connection and creates/migrates all tables.
/// Instantiated as a singleton via DI.
/// </summary>
public class AppDatabase
{
    private readonly SQLiteAsyncConnection _connection;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _isInitialised;

    private sealed class TableInfoColumn
    {
        public string name { get; set; } = string.Empty;
    }

    public AppDatabase(string dbPath)
    {
        _connection = new SQLiteAsyncConnection(dbPath, SQLiteOpenFlags.ReadWrite |
                                                         SQLiteOpenFlags.Create |
                                                         SQLiteOpenFlags.SharedCache);
    }

    /// <summary>
    /// Initialises the database by creating all required tables if they don't exist.
    /// Safe to call multiple times; concurrent callers await the same initialization.
    /// </summary>
    public async Task InitialiseAsync()
    {
        if (_isInitialised) return;

        await _initLock.WaitAsync();
        try
        {
            if (_isInitialised) return;

            await _connection.CreateTableAsync<ExtractionRequest>();
            await _connection.CreateTableAsync<ExtractionResult>();
            await _connection.CreateTableAsync<ExtractionWorkflow>();
            await _connection.CreateTableAsync<ExecutionLog>();

            // Apply schema migrations for new columns
            await MigrateSchemaAsync();
            _isInitialised = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    /// <summary>
    /// Applies schema migrations to add new columns to existing tables.
    /// Uses PRAGMA table_info with a typed DTO to check if columns exist before adding them.
    /// </summary>
    private async Task MigrateSchemaAsync()
    {
        // ExtractionRequest updates
        await AddColumnIfMissingAsync("ExtractionRequest", "Type", "INTEGER DEFAULT 0");
        await AddColumnIfMissingAsync("ExtractionRequest", "CssSelector", "TEXT");
        await AddColumnIfMissingAsync("ExtractionRequest", "LastSuccessRun", "INTEGER");
        await AddColumnIfMissingAsync("ExtractionRequest", "RecoveryFailCount", "INTEGER DEFAULT 0");

        // ExtractionResult updates
        await AddColumnIfMissingAsync("ExtractionResult", "ResultType", "TEXT");
        await AddColumnIfMissingAsync("ExtractionResult", "StructuredContent", "TEXT");
        await AddColumnIfMissingAsync("ExtractionResult", "ComparisonSnapshot", "TEXT");

        // ExecutionLog updates
        await AddColumnIfMissingAsync("ExecutionLog", "ContentHash", "TEXT");
        await AddColumnIfMissingAsync("ExecutionLog", "FailedTool", "TEXT");
        await AddColumnIfMissingAsync("ExecutionLog", "FailedStepIndex", "INTEGER");
        await AddColumnIfMissingAsync("ExecutionLog", "ResponseSizeBytes", "INTEGER");
        await AddColumnIfMissingAsync("ExecutionLog", "HttpStatusCode", "INTEGER");
    }

    /// <summary>
    /// Helper to add a column if it doesn't already exist.
    /// Logs individual migration failures without aborting remaining migrations.
    /// </summary>
    private async Task AddColumnIfMissingAsync(string tableName, string columnName, string columnType)
    {
        try
        {
            var columns = await _connection.QueryAsync<TableInfoColumn>($"PRAGMA table_info(\"{tableName}\")");
            var exists = columns.Any(c => string.Equals(c.name, columnName, StringComparison.OrdinalIgnoreCase));

            if (!exists)
            {
                await _connection.ExecuteAsync($"ALTER TABLE \"{tableName}\" ADD COLUMN \"{columnName}\" {columnType}");
                System.Diagnostics.Debug.WriteLine($"[AppDatabase] Added column {columnName} to {tableName}");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AppDatabase] Migration error on {tableName}.{columnName}: {ex}");
            Console.Error.WriteLine($"[AppDatabase] Migration error on {tableName}.{columnName}: {ex.Message}");
        }
    }

    /// <summary>Exposes the underlying connection for use by repositories.</summary>
    public SQLiteAsyncConnection Connection => _connection;
}
