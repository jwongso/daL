using System.Data.Common;
using DataAccess.Core.Abstractions;
using Npgsql;

namespace DataAccess.PostgreSQL;

/// <summary>
/// PostgreSQL database provider implementation
/// </summary>
public class PostgreSqlProvider : IDbProvider
{
    public string ProviderName => "PostgreSQL";

    public ISqlDialect Dialect { get; }

    public PostgreSqlProvider()
    {
        Dialect = new PostgreSqlDialect();
    }

    public DbConnection CreateConnection(string connectionString)
    {
        return new NpgsqlConnection(connectionString);
    }

    public DbParameter CreateParameter(string name, object? value)
    {
        return new NpgsqlParameter(name, value ?? DBNull.Value);
    }
}
