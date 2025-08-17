using DataAccess.Core.Abstractions;

namespace DataAccess.MariaDB;

/// <summary>
/// MariaDB SQL dialect implementation
/// </summary>
public class MariaDbDialect : ISqlDialect
{
    public string ParameterPrefix => "@";

    public string CurrentTimestampFunction => "NOW()";

    public bool SupportsReturning => true; // MariaDB 10.5+ supports RETURNING

    public string BooleanTrue => "1";

    public string BooleanFalse => "0";

    public string QuoteIdentifier(string identifier)
    {
        return $"`{identifier}`";
    }

    public string BuildLimitClause(int limit, int? offset = null)
    {
        if (offset.HasValue)
        {
            return $"LIMIT {offset.Value}, {limit}";
        }
        return $"LIMIT {limit}";
    }

    public string GetLastInsertIdQuery()
    {
        return "SELECT LAST_INSERT_ID()";
    }
}
