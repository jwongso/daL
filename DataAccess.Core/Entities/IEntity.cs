namespace DataAccess.Core.Entities;

/// <summary>
/// Base interface for all entities
/// </summary>
public interface IEntity<TId> where TId : IEquatable<TId>
{
    /// <summary>
    /// Gets or sets the unique identifier
    /// </summary>
    TId Id { get; set; }

    /// <summary>
    /// Gets or sets the creation timestamp
    /// </summary>
    DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the last update timestamp
    /// </summary>
    DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Base entity implementation with integer ID
/// </summary>
public abstract class BaseEntity : IEntity<int>
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Base entity implementation with generic ID type
/// </summary>
public abstract class BaseEntity<TId> : IEntity<TId> where TId : IEquatable<TId>
{
    public TId Id { get; set; } = default!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
