namespace DataAccess.Example.Api.Configuration;

public enum DatabaseProvider
{
    PostgreSQL,
    MySQL,
    SqlServer,
    MariaDB,
    SQLite
}

public class DatabaseOptions
{
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.PostgreSQL;
    public Dictionary<string, string> ConnectionStrings { get; set; } = new();

    public string GetConnectionString()
    {
        return ConnectionStrings.TryGetValue(Provider.ToString(), out var connectionString)
            ? connectionString
            : throw new InvalidOperationException($"No connection string configured for provider {Provider}");
    }
}
