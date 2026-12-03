using BravoWeb.Services;
using Microsoft.Extensions.Configuration;

namespace BravoWeb.Tests;

public class SmtpSettingsStoreTests
{
    [Fact]
    public void Current_UsesAppSettingsWhenNothingHasBeenSaved()
    {
        var root = Path.Combine(Path.GetTempPath(), "bravoweb-smtp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var store = new SmtpSettingsStore(Config(("Smtp:Host", "smtp.example.com"), ("Smtp:Port", "2525"), ("Smtp:From", "from@example.com"), ("Smtp:EnableSsl", "false")), root);

        var current = store.Current();

        Assert.Equal("smtp.example.com", current.Host);
        Assert.Equal(2525, current.Port);
        Assert.Equal("from@example.com", current.FromAddress);
        Assert.False(current.EnableSsl);
        Assert.True(current.IsReady);
    }

    [Fact]
    public void Save_KeepsTheExistingPasswordWhenTheNewOneIsBlank()
    {
        var root = Path.Combine(Path.GetTempPath(), "bravoweb-smtp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var store = new SmtpSettingsStore(Config(), root);

        store.Save(new SmtpSettings
        {
            Host = "smtp.gmail.com",
            Port = 587,
            User = "admin@gmail.com",
            Password = "app-password",
            From = "admin@gmail.com",
            EnableSsl = true
        });
        store.Save(new SmtpSettings
        {
            Host = "smtp.gmail.com",
            Port = 587,
            User = "admin@gmail.com",
            Password = "",
            From = "admin@gmail.com",
            EnableSsl = true
        });

        var current = store.Current();
        var file = File.ReadAllText(Path.Combine(root, "smtp.local.json"));

        Assert.Equal("app-password", current.Password);
        Assert.Contains("app-password", file);
        Assert.True(current.IsReady);
    }

    [Fact]
    public void Save_OverridesTheHostFromAppSettings()
    {
        var root = Path.Combine(Path.GetTempPath(), "bravoweb-smtp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var store = new SmtpSettingsStore(Config(("Smtp:Host", "smtp.example.com"), ("Smtp:Password", "from-config")), root);

        store.Save(new SmtpSettings
        {
            Host = "smtp.gmail.com",
            Port = 587,
            User = "admin@gmail.com",
            Password = "",
            From = "admin@gmail.com",
            EnableSsl = true
        });

        var current = store.Current();

        Assert.Equal("smtp.gmail.com", current.Host);
        Assert.Equal("from-config", current.Password);
        Assert.Equal("admin@gmail.com", current.FromAddress);
    }

    private static IConfiguration Config(params (string Key, string Value)[] values)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(item => item.Key, item => (string?)item.Value))
            .Build();
    }
}
