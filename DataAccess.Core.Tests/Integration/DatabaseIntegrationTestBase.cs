using System.Data.Common;
using DotNet.Testcontainers.Builders;
using Testcontainers.PostgreSql;
using Testcontainers.MySql;
using Testcontainers.MsSql;
using Testcontainers.MariaDb;
using Microsoft.Data.Sqlite;
using DataAccess.Core.Abstractions;
using DataAccess.PostgreSQL;
using DataAccess.MySQL;
using DataAccess.SqlServer;
using DataAccess.MariaDB;
using DataAccess.SQLite;
using DataAccess.Core.Configuration;
using Xunit;

namespace DataAccess.Core.Tests.Integration;

public abstract class DatabaseIntegrationTestBase : IAsyncLifetime
{
    protected DbConnection Connection { get; private set; } = null!;
    protected IDbProvider Provider { get; private set; } = null!;

    private PostgreSqlContainer? _postgresContainer;
    private MySqlContainer? _mysqlContainer;
    private MsSqlContainer? _mssqlContainer;
    private MariaDbContainer? _mariadbContainer;

    protected DatabaseIntegrationTestBase(DatabaseProvider databaseProvider)
    {
        DatabaseProvider = databaseProvider;
        DapperConfiguration.Initialize();
    }

    protected DatabaseProvider DatabaseProvider { get; }

    public async Task InitializeAsync()
    {
        switch (DatabaseProvider)
        {
            case DatabaseProvider.PostgreSQL:
                _postgresContainer = new PostgreSqlBuilder()
                    .WithImage("postgres:16-alpine")
                    .Build();
                await _postgresContainer.StartAsync();
                Provider = new PostgreSqlProvider();
                Connection = Provider.CreateConnection(_postgresContainer.GetConnectionString());
                break;

            case DatabaseProvider.MySQL:
                _mysqlContainer = new MySqlBuilder()
                    .WithImage("mysql:8.2")
                    .Build();
                await _mysqlContainer.StartAsync();
                Provider = new MySqlProvider();
                Connection = Provider.CreateConnection(_mysqlContainer.GetConnectionString());
                break;

            case DatabaseProvider.SqlServer:
                _mssqlContainer = new MsSqlBuilder()
                    .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
                    .WithPassword("Test@123456")
                    .Build();
                await _mssqlContainer.StartAsync();
                Provider = new SqlServerProvider();
                Connection = Provider.CreateConnection(_mssqlContainer.GetConnectionString());
                break;

            case DatabaseProvider.MariaDB:
                _mariadbContainer = new MariaDbBuilder()
                    .WithImage("mariadb:11.2")
                    .Build();
                await _mariadbContainer.StartAsync();
                Provider = new MariaDbProvider();
                Connection = Provider.CreateConnection(_mariadbContainer.GetConnectionString());
                break;

            case DatabaseProvider.SQLite:
                Provider = new SQLiteProvider();
                Connection = Provider.CreateConnection("Data Source=:memory:");
                break;
        }

        await Connection.OpenAsync();
        await InitializeDatabase();
    }

    public async Task DisposeAsync()
    {
        await Connection.CloseAsync();
        Connection.Dispose();

        if (_postgresContainer != null) await _postgresContainer.DisposeAsync();
        if (_mysqlContainer != null) await _mysqlContainer.DisposeAsync();
        if (_mssqlContainer != null) await _mssqlContainer.DisposeAsync();
        if (_mariadbContainer != null) await _mariadbContainer.DisposeAsync();
    }

    private async Task InitializeDatabase()
    {
        string sql = DatabaseProvider switch
        {
            DatabaseProvider.PostgreSQL => @"
                CREATE TABLE IF NOT EXISTS test_entities (
                    id SERIAL PRIMARY KEY,
                    name VARCHAR(100) NOT NULL,
                    description VARCHAR(500),
                    is_active BOOLEAN DEFAULT true,
                    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    updated_at TIMESTAMP
                )",

            DatabaseProvider.MySQL or DatabaseProvider.MariaDB => @"
                CREATE TABLE IF NOT EXISTS test_entities (
                    id INT AUTO_INCREMENT PRIMARY KEY,
                    name VARCHAR(100) NOT NULL,
                    description VARCHAR(500),
                    is_active BOOLEAN DEFAULT true,
                    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    updated_at TIMESTAMP NULL ON UPDATE CURRENT_TIMESTAMP
                )",

            DatabaseProvider.SqlServer => @"
                IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='test_entities' AND xtype='U')
                BEGIN
                    CREATE TABLE test_entities (
                        id INT IDENTITY(1,1) PRIMARY KEY,
                        name VARCHAR(100) NOT NULL,
                        description VARCHAR(500),
                        is_active BIT DEFAULT 1,
                        created_at DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
                        updated_at DATETIME2
                    )
                END",

            DatabaseProvider.SQLite => @"
                CREATE TABLE IF NOT EXISTS test_entities (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    name TEXT NOT NULL,
                    description TEXT,
                    is_active INTEGER DEFAULT 1,
                    created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    updated_at TEXT
                )",

            _ => throw new NotSupportedException()
        };

        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}

public enum DatabaseProvider
{
    PostgreSQL,
    MySQL,
    SqlServer,
    MariaDB,
    SQLite
}
