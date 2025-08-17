using DataAccess.Core.Abstractions;
using DataAccess.Core.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using System.Data.Common;

namespace DataAccess.MySQL.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMySqlDataAccess(
        this IServiceCollection services,
        string connectionString)
    {
        // Register MySQL provider
        services.AddSingleton<IDbProvider, MySqlProvider>();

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
