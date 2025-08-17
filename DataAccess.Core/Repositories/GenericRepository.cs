using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Data.Common;
using System.Reflection;
using System.Text;
using Dapper;
using DataAccess.Core.Abstractions;
using DataAccess.Core.Entities;
using DataAccess.Core.Specifications;
using Microsoft.Extensions.Logging;

namespace DataAccess.Core.Repositories;

/// <summary>
/// Generic repository implementation using Dapper
/// </summary>
public class GenericRepository<TEntity, TId> : IRepository<TEntity, TId>
    where TEntity : class, IEntity<TId>
    where TId : IEquatable<TId>
{
    protected readonly DbConnection _connection;
    protected readonly DbTransaction? _transaction;
    protected readonly IDbProvider _dbProvider;
    protected readonly ILogger<GenericRepository<TEntity, TId>> _logger;

    private readonly string _tableName;
    private readonly string _schemaName;
    private readonly string[] _keyColumns;
    private readonly PropertyInfo[] _properties;
    private readonly PropertyInfo[] _insertableProperties;
    private readonly PropertyInfo[] _updatableProperties;

    public GenericRepository(
        DbConnection connection,
        DbTransaction? transaction,
        IDbProvider dbProvider,
        ILogger<GenericRepository<TEntity, TId>> logger)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _transaction = transaction;
        _dbProvider = dbProvider ?? throw new ArgumentNullException(nameof(dbProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Cache reflection data
        var entityType = typeof(TEntity);
        (_schemaName, _tableName) = GetTableInfo(entityType);
        _keyColumns = GetKeyColumns(entityType);
        _properties = entityType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        _insertableProperties = GetInsertableProperties();
        _updatableProperties = GetUpdatableProperties();
    }

    /// <summary>
    /// Gets the fully qualified table name
    /// </summary>
    protected virtual string GetFullTableName()
    {
        // MySQL, MariaDB, and SQLite don't use schema.table format
        if (_dbProvider.ProviderName == "MySQL" ||
            _dbProvider.ProviderName == "MariaDB" ||
            _dbProvider.ProviderName == "SQLite")
        {
            return _dbProvider.Dialect.QuoteIdentifier(_tableName);
        }

        // PostgreSQL and SQL Server use schema.table format
        var schema = _dbProvider.Dialect.QuoteIdentifier(_schemaName);
        var table = _dbProvider.Dialect.QuoteIdentifier(_tableName);
        return $"{schema}.{table}";
    }

    public virtual async Task<TEntity?> GetByIdAsync(TId id, CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT * FROM {GetFullTableName()} WHERE {_dbProvider.Dialect.QuoteIdentifier("id")} = @id";

        _logger.LogDebug("Executing GetByIdAsync on {Provider}: {Sql}", _dbProvider.ProviderName, sql);

        var parameters = new DynamicParameters();
        parameters.Add("id", id);

        return await _connection.QuerySingleOrDefaultAsync<TEntity>(sql, parameters, _transaction);
    }

    public virtual async Task<IEnumerable<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT * FROM {GetFullTableName()}";

        _logger.LogDebug("Executing GetAllAsync on {Provider}: {Sql}", _dbProvider.ProviderName, sql);

        return await _connection.QueryAsync<TEntity>(sql, transaction: _transaction);
    }

    public virtual async Task<IEnumerable<TEntity>> FindAsync(
        ISpecification<TEntity> specification,
        CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT * FROM {GetFullTableName()} WHERE {specification.ToSql()}";
        var parameters = new DynamicParameters(specification.GetParameters());

        _logger.LogDebug("Executing FindAsync on {Provider}: {Sql} with {@Parameters}",
            _dbProvider.ProviderName, sql, specification.GetParameters());

        return await _connection.QueryAsync<TEntity>(sql, parameters, _transaction);
    }

    public virtual async Task<TEntity?> FindSingleAsync(
        ISpecification<TEntity> specification,
        CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT * FROM {GetFullTableName()} WHERE {specification.ToSql()}";

        // Add limit clause for efficiency
        sql += " " + _dbProvider.Dialect.BuildLimitClause(1);

        var parameters = new DynamicParameters(specification.GetParameters());

        _logger.LogDebug("Executing FindSingleAsync on {Provider}: {Sql} with {@Parameters}",
            _dbProvider.ProviderName, sql, specification.GetParameters());

        return await _connection.QuerySingleOrDefaultAsync<TEntity>(sql, parameters, _transaction);
    }

    public virtual async Task<int> CountAsync(
        ISpecification<TEntity> specification,
        CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT COUNT(*) FROM {GetFullTableName()} WHERE {specification.ToSql()}";
        var parameters = new DynamicParameters(specification.GetParameters());

        _logger.LogDebug("Executing CountAsync on {Provider}: {Sql} with {@Parameters}",
            _dbProvider.ProviderName, sql, specification.GetParameters());

        return await _connection.ExecuteScalarAsync<int>(sql, parameters, _transaction);
    }

    public virtual async Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        if (entity == null) throw new ArgumentNullException(nameof(entity));

        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = null;

        var columns = _insertableProperties.Select(p => _dbProvider.Dialect.QuoteIdentifier(GetColumnName(p)));
        var values = _insertableProperties.Select(p => $"@{p.Name}");

        var sql = new StringBuilder()
            .Append($"INSERT INTO {GetFullTableName()} (")
            .Append(string.Join(", ", columns))
            .Append(") VALUES (")
            .Append(string.Join(", ", values))
            .Append(")");

        if (_dbProvider.Dialect.SupportsReturning)
        {
            sql.Append(" RETURNING *");

            _logger.LogDebug("Executing AddAsync on {Provider}: {Sql}", _dbProvider.ProviderName, sql.ToString());

            var result = await _connection.QuerySingleAsync<TEntity>(sql.ToString(), entity, _transaction);
            return result;
        }
        else
        {
            // For databases without RETURNING support
            sql.Append("; ");
            sql.Append(_dbProvider.Dialect.GetLastInsertIdQuery());

            _logger.LogDebug("Executing AddAsync on {Provider}: {Sql}", _dbProvider.ProviderName, sql.ToString());

            var id = await _connection.ExecuteScalarAsync<object>(sql.ToString(), entity, _transaction);

            // Convert the returned ID to the appropriate type
            if (id != null && id.GetType() != typeof(TId))
            {
                entity.Id = (TId)Convert.ChangeType(id, typeof(TId));
            }
            else
            {
                entity.Id = (TId)id!;
            }

            return entity;
        }
    }

    public virtual async Task<IEnumerable<TEntity>> AddRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
    {
        var entitiesList = entities.ToList();
        if (!entitiesList.Any()) return entitiesList;

        var results = new List<TEntity>();

        foreach (var entity in entitiesList)
        {
            var result = await AddAsync(entity, cancellationToken);
            results.Add(result);
        }

        return results;
    }

    public virtual async Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        if (entity == null) throw new ArgumentNullException(nameof(entity));

        entity.UpdatedAt = DateTime.UtcNow;

        var setColumns = _updatableProperties
            .Select(p => $"{_dbProvider.Dialect.QuoteIdentifier(GetColumnName(p))} = @{p.Name}");

        var sql = new StringBuilder()
            .Append($"UPDATE {GetFullTableName()} SET ")
            .Append(string.Join(", ", setColumns))
            .Append($" WHERE {_dbProvider.Dialect.QuoteIdentifier("id")} = @Id");

        _logger.LogDebug("Executing UpdateAsync on {Provider}: {Sql}", _dbProvider.ProviderName, sql.ToString());

        await _connection.ExecuteAsync(sql.ToString(), entity, _transaction);
    }

    public virtual async Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        if (entity == null) throw new ArgumentNullException(nameof(entity));

        await DeleteByIdAsync(entity.Id, cancellationToken);
    }

    public virtual async Task DeleteByIdAsync(TId id, CancellationToken cancellationToken = default)
    {
        var sql = $"DELETE FROM {GetFullTableName()} WHERE {_dbProvider.Dialect.QuoteIdentifier("id")} = @id";

        _logger.LogDebug("Executing DeleteByIdAsync on {Provider}: {Sql}", _dbProvider.ProviderName, sql);

        var parameters = new DynamicParameters();
        parameters.Add("id", id);

        await _connection.ExecuteAsync(sql, parameters, _transaction);
    }

    public virtual async Task<bool> ExistsAsync(TId id, CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT COUNT(1) FROM {GetFullTableName()} WHERE {_dbProvider.Dialect.QuoteIdentifier("id")} = @id";

        _logger.LogDebug("Executing ExistsAsync on {Provider}: {Sql}", _dbProvider.ProviderName, sql);

        var parameters = new DynamicParameters();
        parameters.Add("id", id);

        var count = await _connection.ExecuteScalarAsync<int>(sql, parameters, _transaction);
        return count > 0;
    }

    public virtual async Task<PagedResult<TEntity>> GetPagedAsync(
        int page,
        int pageSize,
        ISpecification<TEntity>? specification = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1) throw new ArgumentException("Page must be greater than 0", nameof(page));
        if (pageSize < 1) throw new ArgumentException("Page size must be greater than 0", nameof(pageSize));

        var offset = (page - 1) * pageSize;

        // Build the base query
        var baseQuery = new StringBuilder($"FROM {GetFullTableName()}");
        var parameters = new DynamicParameters();

        if (specification != null)
        {
            baseQuery.Append($" WHERE {specification.ToSql()}");
            foreach (var param in specification.GetParameters())
            {
                parameters.Add(param.Key, param.Value);
            }
        }

        // Count query
        var countSql = $"SELECT COUNT(*) {baseQuery}";
        var totalCount = await _connection.ExecuteScalarAsync<int>(countSql, parameters, _transaction);

        // Data query with pagination
        var dataSql = new StringBuilder($"SELECT * {baseQuery}")
            .Append($" ORDER BY {_dbProvider.Dialect.QuoteIdentifier("id")}") // Default ordering
            .Append(" ")
            .Append(_dbProvider.Dialect.BuildLimitClause(pageSize, offset));

        _logger.LogDebug("Executing GetPagedAsync on {Provider}: {Sql} with {@Parameters}",
            _dbProvider.ProviderName, dataSql.ToString(), parameters);

        var items = await _connection.QueryAsync<TEntity>(dataSql.ToString(), parameters, _transaction);

        return new PagedResult<TEntity>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    #region Helper Methods

    private (string schema, string table) GetTableInfo(Type entityType)
    {
        var tableAttr = entityType.GetCustomAttribute<TableAttribute>();
        var tableName = tableAttr?.Name ?? ConvertToSnakeCase(entityType.Name) + "s";
        var schemaName = tableAttr?.Schema ?? GetDefaultSchema();

        return (schemaName, tableName);
    }

    private string GetDefaultSchema()
    {
        return _dbProvider.ProviderName switch
        {
            "SqlServer" => "dbo",
            "MySQL" => _connection.Database,
            "MariaDB" => _connection.Database,
            "SQLite" => "main",  // SQLite's default schema
            _ => "public"
        };
    }

    private string[] GetKeyColumns(Type entityType)
    {
        // For now, we assume a single column named "id"
        // This could be extended to support composite keys
        return new[] { "id" };
    }

    private PropertyInfo[] GetInsertableProperties()
    {
        return _properties
            .Where(p => p.CanWrite &&
                       p.Name != "Id" &&
                       p.GetCustomAttribute<NotMappedAttribute>() == null &&
                       p.GetCustomAttribute<DatabaseGeneratedAttribute>()?.DatabaseGeneratedOption != DatabaseGeneratedOption.Computed)
            .ToArray();
    }

    private PropertyInfo[] GetUpdatableProperties()
    {
        return _properties
            .Where(p => p.CanWrite &&
                       p.Name != "Id" &&
                       p.Name != "CreatedAt" &&
                       p.GetCustomAttribute<NotMappedAttribute>() == null &&
                       p.GetCustomAttribute<DatabaseGeneratedAttribute>()?.DatabaseGeneratedOption != DatabaseGeneratedOption.Computed)
            .ToArray();
    }

    private string GetColumnName(PropertyInfo property)
    {
        var columnAttr = property.GetCustomAttribute<ColumnAttribute>();
        return columnAttr?.Name ?? ConvertToSnakeCase(property.Name);
    }

    private string ConvertToSnakeCase(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        var result = new StringBuilder();
        for (int i = 0; i < input.Length; i++)
        {
            if (i > 0 && char.IsUpper(input[i]))
            {
                result.Append('_');
            }
            result.Append(char.ToLower(input[i]));
        }
        return result.ToString();
    }

    #endregion
}
