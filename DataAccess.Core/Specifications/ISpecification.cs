namespace DataAccess.Core.Specifications;

/// <summary>
/// Specification pattern for building queries
/// </summary>
public interface ISpecification<T>
{
    /// <summary>
    /// Converts the specification to a WHERE clause
    /// </summary>
    /// <param name="tableAlias">Optional table alias for joins</param>
    /// <returns>SQL WHERE clause without the WHERE keyword</returns>
    string ToSql(string? tableAlias = null);

    /// <summary>
    /// Gets the parameters for the SQL query
    /// </summary>
    Dictionary<string, object?> GetParameters();

    /// <summary>
    /// Combines this specification with another using AND
    /// </summary>
    ISpecification<T> And(ISpecification<T> specification);

    /// <summary>
    /// Combines this specification with another using OR
    /// </summary>
    ISpecification<T> Or(ISpecification<T> specification);
}
