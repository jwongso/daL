using DataAccess.Core.Abstractions;

namespace DataAccess.SQLite;

/// <summary>
/// SQLite SQL dialect implementation
/// </summary>
public class SQLiteDialect : ISqlDialect
{
    public string ParameterPrefix => "@";

    public string CurrentTimestampFunction => "datetime('now')";

    public bool SupportsReturning => true; // SQLite 3.35.0+ supports RETURNING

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
            return $"LIMIT {limit} OFFSET {offset.Value}";
        }
        return $"LIMIT {limit}";
    }

    public string GetLastInsertIdQuery()
    {
        return "SELECT last_insert_rowid()";
    }
}
