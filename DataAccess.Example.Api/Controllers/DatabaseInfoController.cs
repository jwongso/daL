using DataAccess.Core.Abstractions;
using DataAccess.Example.Api.Configuration;
using Microsoft.AspNetCore.Mvc;
using System.Data.Common;
using Dapper;

namespace DataAccess.Example.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DatabaseInfoController : ControllerBase
{
    private readonly IDbProvider _dbProvider;
    private readonly DatabaseOptions _databaseOptions;
    private readonly DbConnection _connection;
    private readonly ILogger<DatabaseInfoController> _logger;

    public DatabaseInfoController(
        IDbProvider dbProvider,
        DatabaseOptions databaseOptions,
        DbConnection connection,
        ILogger<DatabaseInfoController> logger)
    {
        _dbProvider = dbProvider;
        _databaseOptions = databaseOptions;
        _connection = connection;
        _logger = logger;
    }

    [HttpGet("info")]
    public ActionResult GetDatabaseInfo()
    {
        return Ok(new
        {
            currentProvider = _databaseOptions.Provider.ToString(),
            providerDetails = new
            {
                name = _dbProvider.ProviderName,
                dialect = new
                {
                    parameterPrefix = _dbProvider.Dialect.ParameterPrefix,
                    currentTimestampFunction = _dbProvider.Dialect.CurrentTimestampFunction,
                    supportsReturning = _dbProvider.Dialect.SupportsReturning,
                    booleanTrue = _dbProvider.Dialect.BooleanTrue,
                    booleanFalse = _dbProvider.Dialect.BooleanFalse
                }
            },
            availableProviders = Enum.GetNames<DatabaseProvider>()
        });
    }

    [HttpGet("provider")]
    public ActionResult GetProviderInfo()
    {
        return Ok(new
        {
            currentProvider = _databaseOptions.Provider.ToString(),
            providerDetails = new
            {
                name = _dbProvider.ProviderName,
                dialect = new
                {
                    parameterPrefix = _dbProvider.Dialect.ParameterPrefix,
                    currentTimestampFunction = _dbProvider.Dialect.CurrentTimestampFunction,
                    supportsReturning = _dbProvider.Dialect.SupportsReturning,
                    booleanTrue = _dbProvider.Dialect.BooleanTrue,
                    booleanFalse = _dbProvider.Dialect.BooleanFalse
                }
            },
            availableProviders = Enum.GetNames<DatabaseProvider>()
        });
    }

    [HttpGet("test-connection")]
    public async Task<ActionResult> TestConnection()
    {
        try
        {
            if (_connection.State != System.Data.ConnectionState.Open)
            {
                await _connection.OpenAsync();
            }

            string query = _dbProvider.ProviderName switch
            {
                "PostgreSQL" => "SELECT version()",
                "MySQL" => "SELECT VERSION()",
                "MariaDB" => "SELECT VERSION()",
                "SqlServer" => "SELECT @@VERSION",
                "SQLite" => "SELECT sqlite_version()",
                _ => "SELECT 1"
            };

            var result = await _connection.QueryFirstOrDefaultAsync<string>(query);

            return Ok(new
            {
                provider = _dbProvider.ProviderName,
                connected = true,
                version = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Connection test failed for {Provider}", _dbProvider.ProviderName);
            return StatusCode(500, new
            {
                provider = _dbProvider.ProviderName,
                connected = false,
                error = ex.Message
            });
        }
        finally
        {
            if (_connection.State == System.Data.ConnectionState.Open)
            {
                await _connection.CloseAsync();
            }
        }
    }

    [HttpGet("schema")]
    public async Task<ActionResult> GetDatabaseSchema()
    {
        try
        {
            if (_connection.State != System.Data.ConnectionState.Open)
            {
                await _connection.OpenAsync();
            }

            string query = _dbProvider.ProviderName switch
            {
                "PostgreSQL" => @"
                    SELECT
                        table_name,
                        column_name,
                        data_type,
                        is_nullable,
                        column_default
                    FROM information_schema.columns
                    WHERE table_schema = 'public' AND table_name = 'users'
                    ORDER BY ordinal_position",

                "MySQL" or "MariaDB" => @"
                    SELECT
                        table_name,
                        column_name,
                        data_type,
                        is_nullable,
                        column_default
                    FROM information_schema.columns
                    WHERE table_schema = DATABASE() AND table_name = 'users'
                    ORDER BY ordinal_position",

                "SqlServer" => @"
                    SELECT
                        TABLE_NAME as table_name,
                        COLUMN_NAME as column_name,
                        DATA_TYPE as data_type,
                        IS_NULLABLE as is_nullable,
                        COLUMN_DEFAULT as column_default
                    FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_NAME = 'users'
                    ORDER BY ORDINAL_POSITION",

                "SQLite" => @"
                    SELECT
                        'users' as table_name,
                        name as column_name,
                        type as data_type,
                        CASE WHEN ""notnull"" = 0 THEN 'YES' ELSE 'NO' END as is_nullable,
                        dflt_value as column_default
                    FROM pragma_table_info('users')",

                _ => throw new NotSupportedException($"Provider {_dbProvider.ProviderName} not supported")
            };

            var columns = await _connection.QueryAsync<dynamic>(query);

            return Ok(new
            {
                provider = _dbProvider.ProviderName,
                schema = columns
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get schema");
            return StatusCode(500, new { error = ex.Message });
        }
        finally
        {
            if (_connection.State == System.Data.ConnectionState.Open)
            {
                await _connection.CloseAsync();
            }
        }
    }

    private string MaskConnectionString(string connectionString)
    {
        // Mask sensitive information in connection string
        var parts = connectionString.Split(';')
            .Select(part =>
            {
                var keyValue = part.Split('=', 2);
                if (keyValue.Length == 2)
                {
                    var key = keyValue[0].Trim().ToLower();
                    if (key.Contains("password") || key.Contains("pwd"))
                    {
                        return $"{keyValue[0]}=****";
                    }
                }
                return part;
            });

        return string.Join(";", parts);
    }
}
