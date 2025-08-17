namespace DataAccess.Core.Specifications;

/// <summary>
/// Base implementation of the specification pattern
/// </summary>
public abstract class BaseSpecification<T> : ISpecification<T>
{
    protected readonly Dictionary<string, object?> _parameters = new();
    private int _parameterCounter = 0;

    public abstract string ToSql(string? tableAlias = null);

    public virtual Dictionary<string, object?> GetParameters() => _parameters;

    protected string AddParameter(object? value)
    {
        var paramName = $"p{_parameterCounter++}";
        _parameters[paramName] = value;
        return $"@{paramName}"; // We'll handle prefix differences in the provider
    }

    public ISpecification<T> And(ISpecification<T> specification)
    {
        return new AndSpecification<T>(this, specification);
    }

    public ISpecification<T> Or(ISpecification<T> specification)
    {
        return new OrSpecification<T>(this, specification);
    }
}
