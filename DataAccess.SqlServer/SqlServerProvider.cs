using System.Data.Common;
using DataAccess.Core.Abstractions;
using Microsoft.Data.SqlClient;

namespace DataAccess.SqlServer;

/// <summary>
/// SQL Server database provider implementation
/// </summary>
public class SqlServerProvider : IDbProvider
{
    public string ProviderName => "SqlServer";

    public ISqlDialect Dialect { get; }

    public SqlServerProvider()
    {
        Dialect = new SqlServerDialect();
    }

    public DbConnection CreateConnection(string connectionString)
    {
        return new SqlConnection(connectionString);
    }

    public DbParameter CreateParameter(string name, object? value)
    {
        return new SqlParameter(name, value ?? DBNull.Value);
    }
}
