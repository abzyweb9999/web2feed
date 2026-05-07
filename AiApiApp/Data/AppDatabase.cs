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
    }

    /// <summary>Exposes the underlying connection for use by repositories.</summary>
    public SQLiteAsyncConnection Connection => _connection;
}
