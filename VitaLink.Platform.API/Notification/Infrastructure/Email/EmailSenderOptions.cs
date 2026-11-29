namespace VitaLink.Platform.API.Notification.Infrastructure.Email;

/// <summary>
///     Configuration of the external email provider, bound from the
///     <c>Notification:Email</c> configuration section.
/// </summary>
/// <remarks>
///     <see cref="ApiKey"/> and <see cref="SmtpPassword"/> are secrets: they must be set with
///     <c>dotnet user-secrets</c> or an environment variable, never in appsettings files or the repository.
/// </remarks>
public class EmailSenderOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Notification:Email";

    /// <summary>Provider API key. When empty, the logging simulator is used instead of the real provider.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Sender email address (for example, <c>onboarding@resend.dev</c>).</summary>
    public string SenderAddress { get; set; } = string.Empty;

    /// <summary>Sender display name.</summary>
    public string SenderName { get; set; } = "VitaLink";

    /// <summary>Indicates whether a real provider can be used.</summary>
    public bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);

    /// <summary>
    ///     Provider to use. <c>Smtp</c> sends through an SMTP server (for example Gmail). When empty, Resend is
    ///     used if <see cref="ApiKey"/> is set and the logging simulator otherwise.
    /// </summary>
    public string? Provider { get; set; }

    /// <summary>SMTP server host.</summary>
    public string SmtpHost { get; set; } = "smtp.gmail.com";

    /// <summary>SMTP server port (587 uses STARTTLS).</summary>
    public int SmtpPort { get; set; } = 587;

    /// <summary>SMTP account. It is also the sender address of the emails.</summary>
    public string? SmtpUser { get; set; }

    /// <summary>SMTP password. For Gmail, an app password.</summary>
    public string? SmtpPassword { get; set; }

    /// <summary>Indicates whether the SMTP provider was selected and has credentials.</summary>
    public bool UsesSmtp =>
        string.Equals(Provider, "Smtp", StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(SmtpUser)
        && !string.IsNullOrWhiteSpace(SmtpPassword);
}