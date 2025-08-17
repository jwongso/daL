using System.Data.Common;
using DataAccess.Core.Abstractions;
using MySqlConnector;

namespace DataAccess.MariaDB;

/// <summary>
/// MariaDB database provider implementation
/// </summary>
public class MariaDbProvider : IDbProvider
{
    public string ProviderName => "MariaDB";

    public ISqlDialect Dialect { get; }

    public MariaDbProvider()
    {
        Dialect = new MariaDbDialect();
    }

    public DbConnection CreateConnection(string connectionString)
    {
        // MariaDB uses MySqlConnector
        return new MySqlConnection(connectionString);
    }

    public DbParameter CreateParameter(string name, object? value)
    {
        return new MySqlParameter(name, value ?? DBNull.Value);
    }
}
