using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace VehicleDocuments.Api.Services;

public class SmtpSettings
{
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string NomAffiche { get; set; } = "Vehicle Documents Manager";
}

public interface IEmailService
{
    Task EnvoyerAsync(
        string destinataire,
        string sujet,
        string corps,
        CancellationToken ct = default);
}

public class EmailService : IEmailService
{
    private readonly SmtpSettings _settings;

    public EmailService(IOptions<SmtpSettings> options)
    {
        _settings = options.Value;
    }

    public async Task EnvoyerAsync(
        string destinataire,
        string sujet,
        string corps,
        CancellationToken ct = default)
    {
        var message = new MimeMessage();

        message.From.Add(
            new MailboxAddress(_settings.NomAffiche, _settings.User));

        message.To.Add(MailboxAddress.Parse(destinataire));
        message.Subject = sujet;
        message.Body = new TextPart("plain") { Text = corps };
        using var client = new SmtpClient(new ProtocolLogger("smtp.log"));

        try
        {
            await client.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.SslOnConnect, ct);

            client.AuthenticationMechanisms.Remove("XOAUTH2");

            await client.AuthenticateAsync(
                _settings.User,
                _settings.Password,
                ct);

            await client.SendAsync(message, ct);
        }
        finally
        {
            if (client.IsConnected)
            {
                await client.DisconnectAsync(true, ct);
            }
        }
    }
}
