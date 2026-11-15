using Microsoft.Extensions.Configuration;

namespace BravoWeb.Data;

public static class DatabaseConfiguration
{
    public const string PostgresFallback =
        "Host=localhost;Port=5432;Database=bravoweb_db;Username=postgres;Password=postgres;Timeout=30;Command Timeout=30;Keepalive=30";

    public const string SqliteFallback = "Data Source=BravoWeb.db";

    public static bool IsSqlite(IConfiguration configuration)
    {
        var dbProvider = configuration.GetValue<string>("DatabaseProvider") ?? "PostgreSQL";
        return dbProvider.Equals("SQLite", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Returns the configured connection string. In Development, a missing value uses the local fallback
    /// so Visual Studio can start when appsettings.json (gitignored) has not been created yet.
    /// A non-empty configured value is never replaced.
    /// </summary>
    public static string Resolve(IConfiguration configuration, string name, string developmentFallback, bool isDevelopment, out bool usedFallback)
    {
        var value = configuration.GetConnectionString(name);
        if (!string.IsNullOrWhiteSpace(value))
        {
            usedFallback = false;
            return value;
        }

        if (isDevelopment)
        {
            usedFallback = true;
            return developmentFallback;
        }

        usedFallback = false;
        throw new InvalidOperationException(
            $"Connection string '{name}' is empty. " +
            "Copy BravoWeb/appsettings.Example.json to BravoWeb/appsettings.json and set the database password, " +
            "or set the ConnectionStrings__" + name + " environment variable.");
    }
}
