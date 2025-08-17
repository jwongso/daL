using System.Diagnostics;
using DataAccess.Core.Abstractions;
using DataAccess.Core.Configuration;
using DataAccess.Core.Repositories;
using DataAccess.Core.UnitOfWork;
using DataAccess.Example.Api.Configuration;
using DataAccess.Example.Api.Models;
using DataAccess.PostgreSQL;
using DataAccess.MySQL;
using DataAccess.SqlServer;
using DataAccess.MariaDB;
using DataAccess.SQLite;
using Bogus;

namespace DataAccess.Example.Api.Services;

public interface IBenchmarkService
{
    Task<BenchmarkSession> RunCompleteBenchmarkAsync(int recordCount = 1000);
    Task<BenchmarkResult> RunInsertBenchmarkAsync(string provider, int recordCount);
    Task<BenchmarkResult> RunQueryBenchmarkAsync(string provider, int recordCount);
    Task<BenchmarkResult> RunUpdateBenchmarkAsync(string provider, int recordCount);
    Task<BenchmarkResult> RunDeleteBenchmarkAsync(string provider, int recordCount);
    Task<BenchmarkResult> RunComplexQueryBenchmarkAsync(string provider);
    Task InitializeBenchmarkDatabaseAsync(string provider);
    Task CleanupBenchmarkDatabaseAsync(string provider);
}

public class BenchmarkService : IBenchmarkService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<BenchmarkService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<string, Func<IDbProvider>> _providerFactories;

    public BenchmarkService(
        IConfiguration configuration,
        ILogger<BenchmarkService> logger,
        IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _logger = logger;
        _serviceProvider = serviceProvider;
        DapperConfiguration.Initialize();

        // Initialize provider factories using DI
        _providerFactories = new Dictionary<string, Func<IDbProvider>>(StringComparer.OrdinalIgnoreCase)
        {
            ["PostgreSQL"] = () => _serviceProvider.GetRequiredService<DataAccess.PostgreSQL.PostgreSqlProvider>(),
            ["MySQL"] = () => _serviceProvider.GetRequiredService<DataAccess.MySQL.MySqlProvider>(),
            ["MariaDB"] = () => _serviceProvider.GetRequiredService<DataAccess.MariaDB.MariaDbProvider>(), // Fixed
            ["SqlServer"] = () => _serviceProvider.GetRequiredService<DataAccess.SqlServer.SqlServerProvider>(),
            ["SQLite"] = () => _serviceProvider.GetRequiredService<DataAccess.SQLite.SQLiteProvider>()
        };
    }

    public async Task<BenchmarkSession> RunCompleteBenchmarkAsync(int recordCount = 1000)
    {
        var session = new BenchmarkSession
        {
            SessionId = Guid.NewGuid(),
            StartedAt = DateTime.UtcNow,
            Results = new List<BenchmarkResult>()
        };

        var providers = new[] { "PostgreSQL", "MySQL", "SqlServer", "MariaDB", "SQLite" };

        foreach (var provider in providers)
        {
            try
            {
                _logger.LogInformation("Starting benchmark for {Provider}", provider);

                // Initialize database
                await InitializeBenchmarkDatabaseAsync(provider);

                // Run benchmarks
                session.Results.Add(await RunInsertBenchmarkAsync(provider, recordCount));
                session.Results.Add(await RunQueryBenchmarkAsync(provider, recordCount));
                session.Results.Add(await RunUpdateBenchmarkAsync(provider, recordCount));
                session.Results.Add(await RunComplexQueryBenchmarkAsync(provider));
                session.Results.Add(await RunDeleteBenchmarkAsync(provider, recordCount));

                // Cleanup
                await CleanupBenchmarkDatabaseAsync(provider);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Benchmark failed for {Provider}", provider);
                session.Results.Add(new BenchmarkResult
                {
                    DatabaseProvider = provider,
                    Operation = "Error",
                    Success = false,
                    ErrorMessage = ex.Message,
                    RecordCount = recordCount,
                    ElapsedMilliseconds = 0,
                    AverageMillisecondsPerRecord = 0,
                    ExecutedAt = DateTime.UtcNow
                });
            }
        }

        session.IsComplete = true;

        return session;
    }

    public async Task<BenchmarkResult> RunInsertBenchmarkAsync(string provider, int recordCount)
    {
        var (dbProvider, connection) = CreateProviderAndConnection(provider);
        await connection.OpenAsync();

        try
        {
            var repository = new GenericRepository<BenchmarkDevice, int>(
                connection, null, dbProvider,
                _serviceProvider.GetRequiredService<ILogger<GenericRepository<BenchmarkDevice, int>>>());

            var faker = new Faker<BenchmarkDevice>()
                .RuleFor(d => d.DeviceId, f => $"DEV-{f.Random.AlphaNumeric(10)}")
                .RuleFor(d => d.PatientName, f => f.Name.FullName())
                .RuleFor(d => d.SerialNumber, f => $"SN-{f.Random.Number(100000, 999999)}")
                .RuleFor(d => d.BatteryLevel, f => f.Random.Number(20, 100))
                .RuleFor(d => d.SignalStrength, f => f.Random.Number(-90, -40))
                .RuleFor(d => d.Temperature, f => f.Random.Decimal(20, 30))
                .RuleFor(d => d.IsActive, f => f.Random.Bool())
                .RuleFor(d => d.CreatedAt, f => DateTime.UtcNow);

            var devices = faker.Generate(recordCount);

            var stopwatch = Stopwatch.StartNew();
            foreach (var device in devices)
            {
                await repository.AddAsync(device);
            }
            stopwatch.Stop();

            return new BenchmarkResult
            {
                DatabaseProvider = provider,
                Operation = "Insert",
                RecordCount = recordCount,
                ElapsedMilliseconds = stopwatch.ElapsedMilliseconds,
                AverageMillisecondsPerRecord = stopwatch.ElapsedMilliseconds / (double)recordCount,
                Success = true,
                ExecutedAt = DateTime.UtcNow
            };
        }
        finally
        {
            await connection.CloseAsync();
            connection.Dispose();
        }
    }

    public async Task<BenchmarkResult> RunQueryBenchmarkAsync(string provider, int recordCount)
    {
        var (dbProvider, connection) = CreateProviderAndConnection(provider);
        await connection.OpenAsync();

        try
        {
            var repository = new GenericRepository<BenchmarkDevice, int>(
                connection, null, dbProvider,
                _serviceProvider.GetRequiredService<ILogger<GenericRepository<BenchmarkDevice, int>>>());

            var stopwatch = Stopwatch.StartNew();

            // Query all records
            var allDevices = await repository.GetAllAsync();

            // Query with pagination
            for (int page = 1; page <= 10; page++)
            {
                await repository.GetPagedAsync(page, 100);
            }

            // Query individual records
            for (int i = 1; i <= Math.Min(100, recordCount); i++)
            {
                await repository.GetByIdAsync(i);
            }

            stopwatch.Stop();

            return new BenchmarkResult
            {
                DatabaseProvider = provider,
                Operation = "Query",
                RecordCount = recordCount,
                ElapsedMilliseconds = stopwatch.ElapsedMilliseconds,
                AverageMillisecondsPerRecord = stopwatch.ElapsedMilliseconds / (double)(111), // All + 10 pages + 100 individual
                Success = true
            };
        }
        finally
        {
            await connection.CloseAsync();
            connection.Dispose();
        }
    }

    public async Task<BenchmarkResult> RunUpdateBenchmarkAsync(string provider, int recordCount)
    {
        var (dbProvider, connection) = CreateProviderAndConnection(provider);
        await connection.OpenAsync();

        try
        {
            var repository = new GenericRepository<BenchmarkDevice, int>(
                connection, null, dbProvider,
                _serviceProvider.GetRequiredService<ILogger<GenericRepository<BenchmarkDevice, int>>>());

            var stopwatch = Stopwatch.StartNew();

            // Update first 100 records
            for (int i = 1; i <= Math.Min(100, recordCount); i++)
            {
                var device = await repository.GetByIdAsync(i);
                if (device != null)
                {
                    device.BatteryLevel = Random.Shared.Next(20, 100);
                    device.Temperature = (decimal)(Random.Shared.NextDouble() * 10 + 20);
                    await repository.UpdateAsync(device);
                }
            }

            stopwatch.Stop();

            return new BenchmarkResult
            {
                DatabaseProvider = provider,
                Operation = "Update",
                RecordCount = Math.Min(100, recordCount),
                ElapsedMilliseconds = stopwatch.ElapsedMilliseconds,
                AverageMillisecondsPerRecord = stopwatch.ElapsedMilliseconds / (double)Math.Min(100, recordCount),
                Success = true
            };
        }
        finally
        {
            await connection.CloseAsync();
            connection.Dispose();
        }
    }

    public async Task<BenchmarkResult> RunDeleteBenchmarkAsync(string provider, int recordCount)
    {
        var (dbProvider, connection) = CreateProviderAndConnection(provider);
        await connection.OpenAsync();

        try
        {
            var repository = new GenericRepository<BenchmarkDevice, int>(
                connection, null, dbProvider,
                _serviceProvider.GetRequiredService<ILogger<GenericRepository<BenchmarkDevice, int>>>());

            var stopwatch = Stopwatch.StartNew();

            // Delete all records
            for (int i = 1; i <= recordCount; i++)
            {
                await repository.DeleteByIdAsync(i);
            }

            stopwatch.Stop();

            return new BenchmarkResult
            {
                DatabaseProvider = provider,
                Operation = "Delete",
                RecordCount = recordCount,
                ElapsedMilliseconds = stopwatch.ElapsedMilliseconds,
                AverageMillisecondsPerRecord = stopwatch.ElapsedMilliseconds / (double)recordCount,
                Success = true
            };
        }
        finally
        {
            await connection.CloseAsync();
            connection.Dispose();
        }
    }

    public async Task<BenchmarkResult> RunComplexQueryBenchmarkAsync(string provider)
    {
        var (dbProvider, connection) = CreateProviderAndConnection(provider);
        await connection.OpenAsync();

        try
        {
            using var command = connection.CreateCommand();

            // Complex aggregation query
            command.CommandText = @"
                SELECT
                    COUNT(*) as total,
                    AVG(battery_level) as avg_battery,
                    MIN(battery_level) as min_battery,
                    MAX(battery_level) as max_battery
                FROM benchmark_devices
                WHERE is_active = " + (dbProvider.ProviderName == "PostgreSQL" ? "true" : "1");

            var stopwatch = Stopwatch.StartNew();

            for (int i = 0; i < 100; i++)
            {
                await command.ExecuteScalarAsync();
            }

            stopwatch.Stop();

            return new BenchmarkResult
            {
                DatabaseProvider = provider,
                Operation = "ComplexQuery",
                RecordCount = 100,
                ElapsedMilliseconds = stopwatch.ElapsedMilliseconds,
                AverageMillisecondsPerRecord = stopwatch.ElapsedMilliseconds / 100.0,
                Success = true
            };
        }
        finally
        {
            await connection.CloseAsync();
            connection.Dispose();
        }
    }

    public async Task InitializeBenchmarkDatabaseAsync(string provider)
    {
        // Special handling for SQL Server to create database if needed
        if (provider == "SqlServer")
        {
            var masterConnectionString = "Server=localhost,1433;Database=master;User Id=sa;Password=SqlServer123!;TrustServerCertificate=True";
            using var masterConnection = new Microsoft.Data.SqlClient.SqlConnection(masterConnectionString);
            await masterConnection.OpenAsync();

            using var checkDbCommand = masterConnection.CreateCommand();
            checkDbCommand.CommandText = @"
                IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'benchmark_db')
                    CREATE DATABASE benchmark_db";
            await checkDbCommand.ExecuteNonQueryAsync();

            await masterConnection.CloseAsync();
        }

        var (dbProvider, connection) = CreateProviderAndConnection(provider);
        await connection.OpenAsync();

        try
        {
            using var command = connection.CreateCommand();

            // Drop table if exists
            command.CommandText = provider switch
            {
                "SqlServer" => @"
                    IF EXISTS (SELECT * FROM sysobjects WHERE name='benchmark_devices' AND xtype='U')
                        DROP TABLE benchmark_devices",
                _ => "DROP TABLE IF EXISTS benchmark_devices"
            };
            await command.ExecuteNonQueryAsync();

            // Create table with updated_at column
            command.CommandText = provider switch
            {
                "PostgreSQL" => @"
                    CREATE TABLE benchmark_devices (
                        id SERIAL PRIMARY KEY,
                        device_id VARCHAR(20),
                        patient_name VARCHAR(200),
                        serial_number VARCHAR(50),
                        battery_level INTEGER,
                        signal_strength INTEGER,
                        temperature DECIMAL(5,2),
                        is_active BOOLEAN,
                        created_at TIMESTAMP,
                        updated_at TIMESTAMP
                    )",
                "MySQL" or "MariaDB" => @"
                    CREATE TABLE benchmark_devices (
                        id INT AUTO_INCREMENT PRIMARY KEY,
                        device_id VARCHAR(20),
                        patient_name VARCHAR(200),
                        serial_number VARCHAR(50),
                        battery_level INT,
                        signal_strength INT,
                        temperature DECIMAL(5,2),
                        is_active BOOLEAN,
                        created_at TIMESTAMP,
                        updated_at TIMESTAMP
                    )",
                "SqlServer" => @"
                    CREATE TABLE benchmark_devices (
                        id INT IDENTITY(1,1) PRIMARY KEY,
                        device_id VARCHAR(20),
                        patient_name VARCHAR(200),
                        serial_number VARCHAR(50),
                        battery_level INT,
                        signal_strength INT,
                        temperature DECIMAL(5,2),
                        is_active BIT,
                        created_at DATETIME2,
                        updated_at DATETIME2
                    )",
                "SQLite" => @"
                    CREATE TABLE benchmark_devices (
                        id INTEGER PRIMARY KEY AUTOINCREMENT,
                        device_id TEXT,
                        patient_name TEXT,
                        serial_number TEXT,
                        battery_level INTEGER,
                        signal_strength INTEGER,
                        temperature REAL,
                        is_active INTEGER,
                        created_at TEXT,
                        updated_at TEXT
                    )",
                _ => throw new NotSupportedException($"Provider {provider} not supported")
            };

            await command.ExecuteNonQueryAsync();
        }
        finally
        {
            await connection.CloseAsync();
            connection.Dispose();
        }
    }

    public async Task CleanupBenchmarkDatabaseAsync(string provider)
    {
        var (dbProvider, connection) = CreateProviderAndConnection(provider);
        await connection.OpenAsync();

        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = provider switch
            {
                "SqlServer" => @"
                    IF EXISTS (SELECT * FROM sysobjects WHERE name='benchmark_devices' AND xtype='U')
                        DROP TABLE benchmark_devices",
                _ => "DROP TABLE IF EXISTS benchmark_devices"
            };
            await command.ExecuteNonQueryAsync();
        }
        finally
        {
            await connection.CloseAsync();
            connection.Dispose();
        }
    }

    private (IDbProvider provider, System.Data.Common.DbConnection connection) CreateProviderAndConnection(string providerName)
    {
        IDbProvider dbProvider = providerName switch
        {
            "PostgreSQL" => _serviceProvider.GetService<DataAccess.PostgreSQL.PostgreSqlProvider>() ?? new DataAccess.PostgreSQL.PostgreSqlProvider(),
            "MySQL" => _serviceProvider.GetService<DataAccess.MySQL.MySqlProvider>() ?? new DataAccess.MySQL.MySqlProvider(),
            "SqlServer" => _serviceProvider.GetService<DataAccess.SqlServer.SqlServerProvider>() ?? new DataAccess.SqlServer.SqlServerProvider(),
            "MariaDB" => _serviceProvider.GetService<DataAccess.MariaDB.MariaDbProvider>() ?? new DataAccess.MariaDB.MariaDbProvider(), // Fixed: MariaDbProvider
            "SQLite" => _serviceProvider.GetService<DataAccess.SQLite.SQLiteProvider>() ?? new DataAccess.SQLite.SQLiteProvider(),
            _ => throw new NotSupportedException($"Provider {providerName} not supported")
        };

        // Get connection string from configuration
        var databaseOptions = _configuration.GetSection("Database").Get<DatabaseOptions>();

        if (databaseOptions?.ConnectionStrings == null || !databaseOptions.ConnectionStrings.TryGetValue(providerName, out var connectionString))
        {
            throw new InvalidOperationException($"Connection string for {providerName} not found in Database:ConnectionStrings:{providerName}");
        }

        var connection = dbProvider.CreateConnection(connectionString);
        return (dbProvider, connection);
    }
}
