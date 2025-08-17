using System.Data;
using System.Data.Common;

namespace DataAccess.Core.Abstractions;

/// <summary>
/// Defines the contract for database-specific implementations
/// </summary>
public interface IDbProvider
{
    /// <summary>
    /// Gets the name of the database provider (e.g., PostgreSQL, MySQL, SqlServer)
    /// </summary>
    string ProviderName { get; }

    /// <summary>
    /// Creates a new database connection
    /// </summary>
    DbConnection CreateConnection(string connectionString);

    /// <summary>
    /// Gets the SQL dialect for this provider
    /// </summary>
    ISqlDialect Dialect { get; }

    /// <summary>
    /// Creates a database parameter
    /// </summary>
    DbParameter CreateParameter(string name, object? value);
}
