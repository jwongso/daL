using System.Data.Common;
using DataAccess.Core.Abstractions;
using Microsoft.Data.Sqlite;

namespace DataAccess.SQLite;

/// <summary>
/// SQLite database provider implementation
/// </summary>
public class SQLiteProvider : IDbProvider
{
    public string ProviderName => "SQLite";

    public ISqlDialect Dialect { get; }

    public SQLiteProvider()
    {
        Dialect = new SQLiteDialect();
    }

    public DbConnection CreateConnection(string connectionString)
    {
        return new SqliteConnection(connectionString);
    }

    public DbParameter CreateParameter(string name, object? value)
    {
        return new SqliteParameter(name, value ?? DBNull.Value);
    }
}
