using System.Net;
using System.Net.Mail;

namespace BravoWeb.Services;

public class SmtpMailSender : IMailSender
{
    private readonly IConfiguration _configuration;

    public SmtpMailSender(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendAsync(string to, string subject, string text)
    {
        var host = _configuration["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
            throw new InvalidOperationException("SMTP is not configured");

        var port = _configuration.GetValue("Smtp:Port", 587);
        var user = _configuration["Smtp:User"];
        var password = _configuration["Smtp:Password"];
        var from = _configuration["Smtp:From"];
        if (string.IsNullOrWhiteSpace(from))
            from = user;
        if (string.IsNullOrWhiteSpace(from))
            throw new InvalidOperationException("SMTP is not configured");

        var enableSsl = _configuration.GetValue("Smtp:EnableSsl", true);
        using var message = new MailMessage(from, to, subject, text);
        using var client = new SmtpClient(host, port) { EnableSsl = enableSsl };
        if (!string.IsNullOrWhiteSpace(user))
            client.Credentials = new NetworkCredential(user, password ?? "");

        await client.SendMailAsync(message);
    }
}
