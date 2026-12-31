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

    public AppDatabase(string dbPath)
    {
        _connection = new SQLiteAsyncConnection(dbPath, SQLiteOpenFlags.ReadWrite |
                                                         SQLiteOpenFlags.Create |
                                                         SQLiteOpenFlags.SharedCache);
    }

    /// <summary>
    /// Initialises the database by creating all required tables if they don't exist.
    /// Must be called once on app startup before any repository is used.
    /// </summary>
    public async Task InitialiseAsync()
    {
        await _connection.CreateTableAsync<ExtractionRequest>();
        await _connection.CreateTableAsync<ExtractionResult>();
        await _connection.CreateTableAsync<ExtractionWorkflow>();
        await _connection.CreateTableAsync<ExecutionLog>();

        // Apply schema migrations for new columns
        await MigrateSchemaAsync();
    }

    /// <summary>
    /// Applies schema migrations to add new columns to existing tables.
    /// Uses PRAGMA to check if columns exist before adding them.
    /// </summary>
    private async Task MigrateSchemaAsync()
    {
        try
        {
            // ExtractionRequest updates
            await AddColumnIfMissingAsync("ExtractionRequest", "Type", "INTEGER DEFAULT 0");
            await AddColumnIfMissingAsync("ExtractionRequest", "CssSelector", "TEXT");

            // ExtractionResult updates
            await AddColumnIfMissingAsync("ExtractionResult", "ResultType", "TEXT");
            await AddColumnIfMissingAsync("ExtractionResult", "StructuredContent", "TEXT");

            // ExecutionLog updates
            await AddColumnIfMissingAsync("ExecutionLog", "ContentHash", "TEXT");
            await AddColumnIfMissingAsync("ExecutionLog", "FailedTool", "TEXT");
            await AddColumnIfMissingAsync("ExecutionLog", "FailedStepIndex", "INTEGER");
            await AddColumnIfMissingAsync("ExecutionLog", "ResponseSizeBytes", "INTEGER");
            await AddColumnIfMissingAsync("ExecutionLog", "HttpStatusCode", "INTEGER");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AppDatabase] Migration error: {ex.Message}");
        }
    }

    /// <summary>
    /// Helper to add a column if it doesn't already exist.
    /// </summary>
    private async Task AddColumnIfMissingAsync(string tableName, string columnName, string columnType)
    {
        var columns = await _connection.QueryAsync<dynamic>($"PRAGMA table_info({tableName})");
        var columnNames = ((IEnumerable<dynamic>)columns).Select(c => (string)c.name).ToList();

        if (!columnNames.Contains(columnName))
        {
            await _connection.ExecuteAsync($"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnType}");
            System.Diagnostics.Debug.WriteLine($"[AppDatabase] Added column {columnName} to {tableName}");
        }
    }

    /// <summary>Exposes the underlying connection for use by repositories.</summary>
    public SQLiteAsyncConnection Connection => _connection;
}
