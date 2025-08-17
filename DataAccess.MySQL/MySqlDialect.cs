using DataAccess.Core.Abstractions;

namespace DataAccess.MySQL;

/// <summary>
/// MySQL SQL dialect implementation
/// </summary>
public class MySqlDialect : ISqlDialect
{
    public string ParameterPrefix => "@";

    public string CurrentTimestampFunction => "NOW()";

    public bool SupportsReturning => false;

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
