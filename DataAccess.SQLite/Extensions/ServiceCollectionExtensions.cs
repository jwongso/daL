using DataAccess.Core.Abstractions;
using DataAccess.Core.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using System.Data.Common;

namespace DataAccess.SQLite.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSQLiteDataAccess(
        this IServiceCollection services,
        string connectionString)
    {
        // Register SQLite provider
        services.AddSingleton<IDbProvider, SQLiteProvider>();

        // Register connection factory
        services.AddScoped<DbConnection>(sp =>
        {
            var provider = sp.GetRequiredService<IDbProvider>();
            return provider.CreateConnection(connectionString);
        });

        // Register Unit of Work
        services.AddScoped<IUnitOfWork, GenericUnitOfWork>();

        return services;
    }
}
