using BravoWeb.Data;
using Microsoft.Extensions.Configuration;

namespace BravoWeb.Tests;

public class DatabaseConfigurationTests
{
    [Fact]
    public void Resolve_KeepsAConfiguredConnectionString()
    {
        var config = Config(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Host=db;Database=bravoweb_db"
        });

        var value = DatabaseConfiguration.Resolve(
            config, "DefaultConnection", DatabaseConfiguration.PostgresFallback, isDevelopment: true, out var usedFallback);

        Assert.False(usedFallback);
        Assert.Equal("Host=db;Database=bravoweb_db", value);
    }

    [Fact]
    public void Resolve_UsesTheLocalFallbackOnlyInDevelopment()
    {
        var config = Config(new Dictionary<string, string?>());

        var value = DatabaseConfiguration.Resolve(
            config, "DefaultConnection", DatabaseConfiguration.PostgresFallback, isDevelopment: true, out var usedFallback);

        Assert.True(usedFallback);
        Assert.Contains("Database=bravoweb_db", value);
    }

    [Fact]
    public void Resolve_ThrowsWhenProductionHasNoConnectionString()
    {
        var config = Config(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "   "
        });

        var error = Assert.Throws<InvalidOperationException>(() =>
            DatabaseConfiguration.Resolve(
                config, "DefaultConnection", DatabaseConfiguration.PostgresFallback, isDevelopment: false, out _));

        Assert.Contains("DefaultConnection", error.Message);
        Assert.Contains("appsettings.Example.json", error.Message);
    }

    [Theory]
    [InlineData("SQLite", true)]
    [InlineData("sqlite", true)]
    [InlineData("PostgreSQL", false)]
    [InlineData(null, false)]
    public void IsSqlite_ReadsTheProvider(string? provider, bool expected)
    {
        var values = new Dictionary<string, string?>();
        if (provider != null)
            values["DatabaseProvider"] = provider;

        Assert.Equal(expected, DatabaseConfiguration.IsSqlite(Config(values)));
    }

    private static IConfiguration Config(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
