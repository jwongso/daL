using DataAccess.Core.Abstractions;

namespace DataAccess.SqlServer;

/// <summary>
/// SQL Server SQL dialect implementation
/// </summary>
public class SqlServerDialect : ISqlDialect
{
    public string ParameterPrefix => "@";

    public string CurrentTimestampFunction => "GETUTCDATE()";

    public bool SupportsReturning => false; // Uses OUTPUT clause instead

    public string BooleanTrue => "1";

    public string BooleanFalse => "0";

    public string QuoteIdentifier(string identifier)
    {
        return $"[{identifier}]";
    }

    public string BuildLimitClause(int limit, int? offset = null)
    {
        if (offset.HasValue)
        {
            // SQL Server 2012+ syntax (requires ORDER BY)
            return $"OFFSET {offset.Value} ROWS FETCH NEXT {limit} ROWS ONLY";
        }
        // For simple queries without offset
        // Note: TOP is not part of standard LIMIT clause, needs special handling
        return $"OFFSET 0 ROWS FETCH NEXT {limit} ROWS ONLY";
    }

    public string GetLastInsertIdQuery()
    {
        return "SELECT SCOPE_IDENTITY()";
    }
}
