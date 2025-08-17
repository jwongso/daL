namespace DataAccess.Core.Specifications;

internal class AndSpecification<T> : ISpecification<T>
{
    private readonly ISpecification<T> _left;
    private readonly ISpecification<T> _right;

    public AndSpecification(ISpecification<T> left, ISpecification<T> right)
    {
        _left = left;
        _right = right;
    }

    public string ToSql(string? tableAlias = null)
    {
        return $"({_left.ToSql(tableAlias)}) AND ({_right.ToSql(tableAlias)})";
    }

    public Dictionary<string, object?> GetParameters()
    {
        var parameters = new Dictionary<string, object?>();

        // Merge parameters from both specifications
        // If there are conflicts, append a suffix to make them unique
        foreach (var param in _left.GetParameters())
        {
            parameters[param.Key] = param.Value;
        }

        foreach (var param in _right.GetParameters())
        {
            var key = param.Key;
            var suffix = 1;

            // Handle key collisions by appending a suffix
            while (parameters.ContainsKey(key))
            {
                key = $"{param.Key}_{suffix}";
                suffix++;
            }

            parameters[key] = param.Value;
        }

        return parameters;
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

internal class OrSpecification<T> : ISpecification<T>
{
    private readonly ISpecification<T> _left;
    private readonly ISpecification<T> _right;

    public OrSpecification(ISpecification<T> left, ISpecification<T> right)
    {
        _left = left;
        _right = right;
    }

    public string ToSql(string? tableAlias = null)
    {
        return $"({_left.ToSql(tableAlias)}) OR ({_right.ToSql(tableAlias)})";
    }

    public Dictionary<string, object?> GetParameters()
    {
        var parameters = new Dictionary<string, object?>();

        // Merge parameters from both specifications
        // If there are conflicts, append a suffix to make them unique
        foreach (var param in _left.GetParameters())
        {
            parameters[param.Key] = param.Value;
        }

        foreach (var param in _right.GetParameters())
        {
            var key = param.Key;
            var suffix = 1;

            // Handle key collisions by appending a suffix
            while (parameters.ContainsKey(key))
            {
                key = $"{param.Key}_{suffix}";
                suffix++;
            }

            parameters[key] = param.Value;
        }

        return parameters;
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
