using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace BravoWeb.Services;

public class SmtpSettings
{
    public string Host { get; set; } = "";

    public int Port { get; set; } = 587;

    public string User { get; set; } = "";

    public string Password { get; set; } = "";

    public string From { get; set; } = "";

    public bool EnableSsl { get; set; } = true;

    public string FromAddress => string.IsNullOrWhiteSpace(From) ? User.Trim() : From.Trim();

    public bool IsReady =>
        !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(FromAddress);
}

/// <summary>
/// Mail server used to send OTP codes. A saved smtp.local.json overrides appsettings
/// and is kept out of git. An empty password on save keeps the password already stored.
/// </summary>
public class SmtpSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly IConfiguration _configuration;
    private readonly string _filePath;
    private readonly object _gate = new();

    public SmtpSettingsStore(IConfiguration configuration, string contentRoot)
    {
        _configuration = configuration;
        _filePath = Path.Combine(contentRoot, "smtp.local.json");
    }

    public SmtpSettings Current()
    {
        lock (_gate)
        {
            var settings = FromConfiguration();
            var file = ReadFile();
            if (file == null)
                return settings;

            if (!string.IsNullOrWhiteSpace(file.Host))
                settings.Host = file.Host.Trim();
            if (file.Port is > 0 and <= 65535)
                settings.Port = file.Port;
            settings.User = file.User?.Trim() ?? "";
            if (!string.IsNullOrWhiteSpace(file.Password))
                settings.Password = file.Password;
            settings.From = file.From?.Trim() ?? "";
            settings.EnableSsl = file.EnableSsl;
            return settings;
        }
    }

    public void Save(SmtpSettings incoming)
    {
        lock (_gate)
        {
            var current = CurrentUnlocked();
            var stored = new SmtpSettings
            {
                Host = (incoming.Host ?? "").Trim(),
                Port = incoming.Port is > 0 and <= 65535 ? incoming.Port : 587,
                User = (incoming.User ?? "").Trim(),
                Password = string.IsNullOrEmpty(incoming.Password) ? current.Password : incoming.Password,
                From = (incoming.From ?? "").Trim(),
                EnableSsl = incoming.EnableSsl
            };

            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            var temp = _filePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(stored, JsonOptions));
            File.Move(temp, _filePath, overwrite: true);
        }
    }

    private SmtpSettings CurrentUnlocked()
    {
        var settings = FromConfiguration();
        var file = ReadFile();
        if (file == null)
            return settings;

        if (!string.IsNullOrWhiteSpace(file.Host))
            settings.Host = file.Host.Trim();
        if (file.Port is > 0 and <= 65535)
            settings.Port = file.Port;
        settings.User = file.User?.Trim() ?? "";
        if (!string.IsNullOrWhiteSpace(file.Password))
            settings.Password = file.Password;
        settings.From = file.From?.Trim() ?? "";
        settings.EnableSsl = file.EnableSsl;
        return settings;
    }

    private SmtpSettings FromConfiguration()
    {
        return new SmtpSettings
        {
            Host = _configuration["Smtp:Host"]?.Trim() ?? "",
            Port = _configuration.GetValue("Smtp:Port", 587),
            User = _configuration["Smtp:User"]?.Trim() ?? "",
            Password = _configuration["Smtp:Password"] ?? "",
            From = _configuration["Smtp:From"]?.Trim() ?? "",
            EnableSsl = _configuration.GetValue("Smtp:EnableSsl", true)
        };
    }

    private SmtpSettings? ReadFile()
    {
        if (!File.Exists(_filePath))
            return null;
        try
        {
            return JsonSerializer.Deserialize<SmtpSettings>(File.ReadAllText(_filePath));
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
