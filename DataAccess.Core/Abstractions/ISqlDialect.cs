namespace DataAccess.Core.Abstractions;

/// <summary>
/// Defines SQL dialect specifics for different database providers
/// </summary>
public interface ISqlDialect
{
    /// <summary>
    /// Gets the parameter prefix (@ for SQL Server/PostgreSQL, ? for MySQL positional)
    /// </summary>
    string ParameterPrefix { get; }

    /// <summary>
    /// Quotes an identifier (table name, column name) according to the database rules
    /// </summary>
    string QuoteIdentifier(string identifier);

    /// <summary>
    /// Gets the current timestamp function for this database
    /// </summary>
    string CurrentTimestampFunction { get; }

    /// <summary>
    /// Indicates if the database supports RETURNING clause
    /// </summary>
    bool SupportsReturning { get; }

    /// <summary>
    /// Gets the string representation of boolean true
    /// </summary>
    string BooleanTrue { get; }

    /// <summary>
    /// Gets the string representation of boolean false
    /// </summary>
    string BooleanFalse { get; }

    /// <summary>
    /// Builds a LIMIT clause for pagination
    /// </summary>
    string BuildLimitClause(int limit, int? offset = null);

    /// <summary>
    /// Gets the last insert ID query
    /// </summary>
    string GetLastInsertIdQuery();
}
