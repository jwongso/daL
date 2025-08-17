using System.Data;
using System.Data.Common;
using Dapper;
using DataAccess.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DataAccess.Core.UnitOfWork;

/// <summary>
/// Generic Unit of Work implementation
/// </summary>
public class GenericUnitOfWork : IUnitOfWork
{
    private readonly DbConnection _connection;
    private readonly IDbProvider _dbProvider;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<GenericUnitOfWork> _logger;

    private readonly Dictionary<Type, object> _repositories = new();
    private DbTransaction? _transaction;
    private bool _disposed;

    public GenericUnitOfWork(
        DbConnection connection,
        IDbProvider dbProvider,
        IServiceProvider serviceProvider,
        ILogger<GenericUnitOfWork> logger)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _dbProvider = dbProvider ?? throw new ArgumentNullException(nameof(dbProvider));
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public bool HasActiveTransaction => _transaction != null;

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction != null)
        {
            _logger.LogWarning("Transaction already started");
            return;
        }

        try
        {
            if (_connection.State != ConnectionState.Open)
            {
                await _connection.OpenAsync(cancellationToken);
            }

            _transaction = await _connection.BeginTransactionAsync(cancellationToken);
            _logger.LogDebug("Transaction started for {Provider}", _dbProvider.ProviderName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to begin transaction");
            throw;
        }
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction == null)
        {
            _logger.LogWarning("No transaction to commit");
            return;
        }

        try
        {
            await _transaction.CommitAsync(cancellationToken);
            _logger.LogDebug("Transaction committed for {Provider}", _dbProvider.ProviderName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to commit transaction");
            throw;
        }
        finally
        {
            await _transaction.DisposeAsync();
            _transaction = null;
            _repositories.Clear(); // Clear repository cache after transaction
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction == null)
        {
            _logger.LogWarning("No transaction to rollback");
            return;
        }

        try
        {
            await _transaction.RollbackAsync(cancellationToken);
            _logger.LogDebug("Transaction rolled back for {Provider}", _dbProvider.ProviderName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to rollback transaction");
            throw;
        }
        finally
        {
            await _transaction.DisposeAsync();
            _transaction = null;
            _repositories.Clear(); // Clear repository cache after transaction
        }
    }

    public TRepository GetRepository<TRepository>() where TRepository : class
    {
        var repositoryType = typeof(TRepository);

        if (_repositories.TryGetValue(repositoryType, out var cachedRepository))
        {
            return (TRepository)cachedRepository;
        }

        // Ensure connection is open
        if (_connection.State != ConnectionState.Open)
        {
            _connection.Open();
        }

        TRepository repository;

        if (repositoryType.IsInterface)
        {
            // For interfaces, we need a factory or service provider to resolve the implementation
            repository = CreateRepositoryFromInterface<TRepository>();
        }
        else
        {
            // For concrete types, create directly
            repository = CreateRepository<TRepository>();
        }

        _repositories[repositoryType] = repository;
        return repository;
    }

    public async Task<int> ExecuteAsync(
        string sql,
        object? parameters = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Executing SQL on {Provider}: {Sql}", _dbProvider.ProviderName, sql);

        if (_connection.State != ConnectionState.Open)
        {
            await _connection.OpenAsync(cancellationToken);
        }

        return await _connection.ExecuteAsync(sql, parameters, _transaction);
    }

    private TRepository CreateRepository<TRepository>() where TRepository : class
    {
        var repositoryType = typeof(TRepository);
        var constructors = repositoryType.GetConstructors();

        foreach (var constructor in constructors.OrderByDescending(c => c.GetParameters().Length))
        {
            var parameters = constructor.GetParameters();
            var parameterValues = new object?[parameters.Length];

            for (int i = 0; i < parameters.Length; i++)
            {
                var parameterType = parameters[i].ParameterType;

                if (parameterType == typeof(DbConnection))
                {
                    parameterValues[i] = _connection;
                }
                else if (parameterType == typeof(DbTransaction))
                {
                    parameterValues[i] = _transaction;
                }
                else if (parameterType == typeof(IDbProvider))
                {
                    parameterValues[i] = _dbProvider;
                }
                else
                {
                    // Try to resolve from service provider
                    parameterValues[i] = _serviceProvider.GetService(parameterType);
                }
            }

            try
            {
                return (TRepository)Activator.CreateInstance(repositoryType, parameterValues)!;
            }
            catch
            {
                // Try next constructor
            }
        }

        throw new InvalidOperationException($"Could not create repository of type {repositoryType.Name}");
    }

    private TRepository CreateRepositoryFromInterface<TRepository>() where TRepository : class
    {
        var interfaceType = typeof(TRepository);
        var implementationType = FindImplementationType(interfaceType);

        if (implementationType == null)
        {
            throw new InvalidOperationException($"No implementation found for repository interface {interfaceType.Name}");
        }

        var createMethod = GetType().GetMethod(nameof(CreateRepository),
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var genericMethod = createMethod.MakeGenericMethod(implementationType);

        return (TRepository)genericMethod.Invoke(this, null)!;
    }

    private Type? FindImplementationType(Type interfaceType)
    {
        // Convention: IUserRepository -> UserRepository
        var expectedName = interfaceType.Name.Substring(1); // Remove 'I' prefix

        // Search in the same assembly as the interface
        var implementationType = interfaceType.Assembly
            .GetTypes()
            .FirstOrDefault(t => t.Name == expectedName && interfaceType.IsAssignableFrom(t));

        if (implementationType != null) return implementationType;

        // Search in all loaded assemblies
        return AppDomain.CurrentDomain
            .GetAssemblies()
            .SelectMany(a => a.GetTypes())
            .FirstOrDefault(t => t.Name == expectedName && interfaceType.IsAssignableFrom(t));
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore();
        Dispose(false);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _transaction?.Dispose();
                if (_connection.State == ConnectionState.Open)
                {
                    _connection.Close();
                }
                _connection.Dispose();
            }
            _disposed = true;
        }
    }

    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (_transaction != null)
        {
            await _transaction.DisposeAsync();
        }

        if (_connection.State == ConnectionState.Open)
        {
            await _connection.CloseAsync();
        }

        await _connection.DisposeAsync();
    }
}
