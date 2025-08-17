namespace DataAccess.Core.Exceptions;

/// <summary>
/// Base exception for data access errors
/// </summary>
public class DataAccessException : Exception
{
    public DataAccessException() : base()
    {
    }

    public DataAccessException(string message) : base(message)
    {
    }

    public DataAccessException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Exception thrown when an entity is not found
/// </summary>
public class EntityNotFoundException : DataAccessException
{
    public Type EntityType { get; }
    public object? Id { get; }

    public EntityNotFoundException(Type entityType, object? id)
        : base($"Entity of type {entityType.Name} with id {id} was not found")
    {
        EntityType = entityType;
        Id = id;
    }

    public EntityNotFoundException(Type entityType, object? id, Exception innerException)
        : base($"Entity of type {entityType.Name} with id {id} was not found", innerException)
    {
        EntityType = entityType;
        Id = id;
    }
}

/// <summary>
/// Exception thrown when there's a concurrency conflict
/// </summary>
public class ConcurrencyException : DataAccessException
{
    public ConcurrencyException()
        : base("A concurrency conflict occurred")
    {
    }

    public ConcurrencyException(string message) : base(message)
    {
    }

    public ConcurrencyException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
