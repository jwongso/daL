using DataAccess.Core.Abstractions;

namespace DataAccess.PostgreSQL;

/// <summary>
/// PostgreSQL SQL dialect implementation
/// </summary>
public class PostgreSqlDialect : ISqlDialect
{
    public string ParameterPrefix => "@";

    public string CurrentTimestampFunction => "CURRENT_TIMESTAMP";

    public bool SupportsReturning => true;

    public string BooleanTrue => "true";

    public string BooleanFalse => "false";

    public string QuoteIdentifier(string identifier)
    {
        return $"\"{identifier}\"";
    }

    public string BuildLimitClause(int limit, int? offset = null)
    {
        if (offset.HasValue)
        {
            return $"LIMIT {limit} OFFSET {offset.Value}";
        }
        return $"LIMIT {limit}";
    }

    public string GetLastInsertIdQuery()
    {
        // PostgreSQL uses RETURNING clause, so this is rarely needed
        return "SELECT LASTVAL()";
    }
}
