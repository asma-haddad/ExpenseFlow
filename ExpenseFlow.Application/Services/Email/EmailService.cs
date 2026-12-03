using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;


namespace ExpenseFlow.Application.Services.Email;

public class EmailService(IConfiguration configuration) : IEmailService
{
    public async Task SendAsync(
       string to,
       string subject,
       string body,
       CancellationToken cancellationToken = default)
    {
        var smtp = configuration.GetRequiredSection("Smtp");

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(smtp["From"]!));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var client = new SmtpClient();

        await client.ConnectAsync(
            smtp["Host"]!,
            587,
            SecureSocketOptions.StartTls,
            cancellationToken);

        await client.AuthenticateAsync(
            smtp["Username"]!,
            smtp["Password"]!,
            cancellationToken);

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
