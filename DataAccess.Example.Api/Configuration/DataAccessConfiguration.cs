using DataAccess.Core.Abstractions;
using DataAccess.Core.Repositories;
using DataAccess.PostgreSQL.Extensions;
using DataAccess.MySQL.Extensions;
using DataAccess.SqlServer.Extensions;
using DataAccess.MariaDB.Extensions;
using DataAccess.SQLite.Extensions;

namespace DataAccess.Example.Api.Configuration;

public static class DataAccessConfiguration
{
    public static IServiceCollection AddDataAccess(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind database options
        var databaseOptions = new DatabaseOptions();
        configuration.GetSection("Database").Bind(databaseOptions);
        services.AddSingleton(databaseOptions);

        var connectionString = databaseOptions.GetConnectionString();

        // Register the appropriate provider based on configuration
        switch (databaseOptions.Provider)
        {
            case DatabaseProvider.PostgreSQL:
                services.AddPostgreSqlDataAccess(connectionString);
                break;

            case DatabaseProvider.MySQL:
                services.AddMySqlDataAccess(connectionString);
                break;

            case DatabaseProvider.SqlServer:
                services.AddSqlServerDataAccess(connectionString);
                break;

            case DatabaseProvider.MariaDB:
                services.AddMariaDbDataAccess(connectionString);
                break;

            case DatabaseProvider.SQLite:
                services.AddSQLiteDataAccess(connectionString);
                break;

            default:
                throw new NotSupportedException($"Database provider {databaseOptions.Provider} is not supported");
        }

        // Register generic repository
        services.AddScoped(typeof(IRepository<,>), typeof(GenericRepository<,>));

        return services;
    }

    // Add this new method for benchmarking
    public static IServiceCollection AddAllDataAccessProvidersForBenchmark(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind database options to get all connection strings
        var databaseOptions = new DatabaseOptions();
        configuration.GetSection("Database").Bind(databaseOptions);

        // Register each provider with a keyed service
        if (databaseOptions.ConnectionStrings.TryGetValue("PostgreSQL", out var pgConnection))
        {
            services.AddSingleton<DataAccess.PostgreSQL.PostgreSqlProvider>();
        }

        if (databaseOptions.ConnectionStrings.TryGetValue("MySQL", out var mysqlConnection))
        {
            services.AddSingleton<DataAccess.MySQL.MySqlProvider>();
        }

        if (databaseOptions.ConnectionStrings.TryGetValue("SqlServer", out var sqlConnection))
        {
            services.AddSingleton<DataAccess.SqlServer.SqlServerProvider>();
        }

        if (databaseOptions.ConnectionStrings.TryGetValue("MariaDB", out var mariaConnection))
        {
            services.AddSingleton<DataAccess.MariaDB.MariaDbProvider>(); // Fixed: MariaDbProvider
        }

        if (databaseOptions.ConnectionStrings.TryGetValue("SQLite", out var sqliteConnection))
        {
            services.AddSingleton<DataAccess.SQLite.SQLiteProvider>();
        }

        return services;
    }
}
