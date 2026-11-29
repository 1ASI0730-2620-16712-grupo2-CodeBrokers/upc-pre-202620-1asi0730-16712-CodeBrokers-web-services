using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using VitaLink.Platform.API.Notification.Domain.Model.ValueObjects;
using VitaLink.Platform.API.Notification.Application.Internal.OutboundServices;

namespace VitaLink.Platform.API.Notification.Infrastructure.Email;

/// <summary>
///     Email sender adapter for an SMTP server, such as Gmail.
/// </summary>
/// <remarks>
///     The emails are sent from the SMTP account itself (<see cref="EmailSenderOptions.SmtpUser"/>), because
///     Gmail only accepts its own account as the sender.
/// </remarks>
public class SmtpEmailSenderService(
    IOptions<EmailSenderOptions> options,
    ILogger<SmtpEmailSenderService> logger) : IEmailSenderService
{
    private readonly EmailSenderOptions _options = options.Value;

    /// <inheritdoc />
    public async Task<DeliveryReceipt> SendAsync(string recipient, MessageContent content, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(recipient))
            throw new ArgumentException("Recipient cannot be null, empty or whitespace.", nameof(recipient));
        ArgumentNullException.ThrowIfNull(content);

        var messageId = $"{Guid.NewGuid():N}@vitalink";

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(_options.SmtpUser!, _options.SenderName),
                Subject = content.Subject,
                Body = content.Body,
                IsBodyHtml = false
            };
            message.To.Add(recipient);
            message.Headers.Add("Message-ID", $"<{messageId}>");

            using var client = new SmtpClient(_options.SmtpHost, _options.SmtpPort)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(_options.SmtpUser, _options.SmtpPassword)
            };

            await client.SendMailAsync(message, cancellationToken);
        }
        catch (Exception exception) when (exception is SmtpException or FormatException or InvalidOperationException)
        {
            logger.LogWarning(exception, "The SMTP server could not send the email");
            throw new InvalidOperationException("Email provider could not send the message.", exception);
        }

        return new DeliveryReceipt(messageId, DateTimeOffset.UtcNow);
    }
}
