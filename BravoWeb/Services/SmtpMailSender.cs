using System.Net;
using System.Net.Mail;

namespace BravoWeb.Services;

public class SmtpMailSender : IMailSender
{
    private readonly SmtpSettingsStore _settings;

    public SmtpMailSender(SmtpSettingsStore settings)
    {
        _settings = settings;
    }

    public async Task SendAsync(string to, string subject, string text)
    {
        var smtp = _settings.Current();
        if (!smtp.IsReady)
            throw new InvalidOperationException("SMTP is not configured");

        using var message = new MailMessage(smtp.FromAddress, to, subject, text);
        using var client = new SmtpClient(smtp.Host, smtp.Port) { EnableSsl = smtp.EnableSsl };
        if (!string.IsNullOrWhiteSpace(smtp.User))
            client.Credentials = new NetworkCredential(smtp.User, smtp.Password ?? "");

        await client.SendMailAsync(message);
    }
}
