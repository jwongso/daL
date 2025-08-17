using System.Data.Common;
using DataAccess.Core.Abstractions;
using MySqlConnector;

namespace DataAccess.MySQL;

/// <summary>
/// MySQL database provider implementation
/// </summary>
public class MySqlProvider : IDbProvider
{
    public string ProviderName => "MySQL";

    public ISqlDialect Dialect { get; }

    public MySqlProvider()
    {
        Dialect = new MySqlDialect();
    }

    public DbConnection CreateConnection(string connectionString)
    {
        return new MySqlConnection(connectionString);
    }

    public DbParameter CreateParameter(string name, object? value)
    {
        return new MySqlParameter(name, value ?? DBNull.Value);
    }
}
