using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VitaLink.Platform.API.ElderCare.Domain.Model.ValueObjects;
using VitaLink.Platform.API.ElderCare.Domain.Repositories;
using VitaLink.Platform.API.IAM.Domain.Model.Aggregates;
using VitaLink.Platform.API.IAM.Domain.Model.ValueObjects;
using VitaLink.Platform.API.IAM.Domain.Repositories;
using VitaLink.Platform.API.Notification.Domain.Model.Errors;
using VitaLink.Platform.API.Notification.Domain.Model.ValueObjects;
using VitaLink.Platform.API.Notification.Application.CommandServices;
using VitaLink.Platform.API.Notification.Domain.Model.Commands;
using VitaLink.Platform.API.Notification.Resources;
using VitaLink.Platform.API.Shared.Application.Model;
using VitaLink.Platform.API.Shared.Domain.Model.ValueObjects;
using NotificationAggregate = VitaLink.Platform.API.Notification.Domain.Model.Aggregates.Notification;

namespace VitaLink.Platform.API.Notification.Application.Internal.EventHandlers;

/// <summary>
///     Notifies a newly raised alert: by email to the family caregivers linked to the older adult and inside the
///     application to the care provider assigned to the older adult.
/// </summary>
/// <remarks>
///     When the older adult has no linked caregiver, the configured fallback recipient is emailed instead.
///     A failure here is logged and never propagated, so the alert stays created even when
///     the email cannot be sent. Repeated calls for the same alert are ignored by the
///     idempotency of <see cref="INotificationCommandService"/>.
/// </remarks>
/// <param name="options">Fallback recipient configuration.</param>
/// <param name="userRepository">IAM user repository, used to resolve the recipients.</param>
/// <param name="olderAdultRepository">ElderCare repository, used to resolve the older adult name.</param>
/// <param name="familyCaregiverLinkRepository">ElderCare repository, used to find the linked caregivers.</param>
/// <param name="careProviderRepository">ElderCare repository, used to find the assigned care provider.</param>
/// <param name="notificationCommandService">Notification command service.</param>
/// <param name="localizer">Localizer for the fallback older adult name and the severity label.</param>
/// <param name="logger">Logger.</param>
public class AlertRaisedEmailNotifier(
    IOptions<AlertRecipientOptions> options,
    IUserRepository userRepository,
    IOlderAdultRepository olderAdultRepository,
    IFamilyCaregiverLinkRepository familyCaregiverLinkRepository,
    ICareProviderRepository careProviderRepository,
    INotificationCommandService notificationCommandService,
    IStringLocalizer<NotificationMessages> localizer,
    ILogger<AlertRaisedEmailNotifier> logger)
{
    /// <summary>
    ///     Sends the email notification of an alert that was just saved.
    /// </summary>
    /// <param name="alertId">Identifier of the saved alert.</param>
    /// <param name="olderAdultId">Older adult the alert is about.</param>
    /// <param name="severity">Severity of the alert.</param>
    /// <param name="cancellationToken">Token to cancel the asynchronous operation.</param>
    public async Task NotifyAsync(Guid alertId, Guid olderAdultId, SeverityLevel severity,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var olderAdult = await olderAdultRepository.FindByIdAsync(new OlderAdultId(olderAdultId), cancellationToken);
            var olderAdultName = olderAdult?.FullName.Display() ?? localizer["NotificationOlderAdultFallback"].Value;
            var severityLabel = localizer[$"NotificationSeverity{severity}"].Value;

            var recipients = new List<(User User, NotificationChannel Channel)>();
            foreach (var caregiver in await ResolveRecipientsAsync(alertId, olderAdultId, cancellationToken))
                recipients.Add((caregiver, NotificationChannel.Email));

            var careProviderUser = await ResolveCareProviderUserAsync(olderAdult?.AssignedProviderId, cancellationToken);
            if (careProviderUser is not null)
                recipients.Add((careProviderUser, NotificationChannel.InApp));

            foreach (var (recipient, channel) in recipients)
            {
                var command = new SendAlertNotificationCommand(
                    alertId,
                    recipient.Id.Value,
                    recipient.Email.Value,
                    olderAdultName,
                    severityLabel,
                    channel);

                var result = await notificationCommandService.Handle(command, cancellationToken);
                if (result is Result<NotificationAggregate, SendAlertNotificationError>.Failure failure)
                    logger.LogWarning("Alert {AlertId} was not notified to recipient {RecipientId} by {Channel}: {Error}",
                        alertId, recipient.Id.Value, channel, failure.Error);
                else
                    logger.LogInformation("Alert {AlertId} was notified to recipient {RecipientId} by {Channel}",
                        alertId, recipient.Id.Value, channel);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "The notification of alert {AlertId} could not be sent", alertId);
        }
    }

    private async Task<User?> ResolveCareProviderUserAsync(Guid? careProviderId, CancellationToken cancellationToken)
    {
        if (careProviderId is null) return null;

        var careProvider = await careProviderRepository.FindByIdAsync(
            new CareProviderId(careProviderId.Value), cancellationToken);
        return careProvider is null
            ? null
            : await userRepository.FindByIdAsync(new UserId(careProvider.UserId), cancellationToken);
    }

    private async Task<IReadOnlyList<User>> ResolveRecipientsAsync(Guid alertId, Guid olderAdultId,
        CancellationToken cancellationToken)
    {
        var recipients = new List<User>();
        var linkedUserIds = await familyCaregiverLinkRepository.FindUserIdsByOlderAdultIdAsync(
            olderAdultId, cancellationToken);
        foreach (var userId in linkedUserIds)
        {
            var user = await userRepository.FindByIdAsync(new UserId(userId), cancellationToken);
            if (user is not null) recipients.Add(user);
        }

        if (recipients.Count > 0) return recipients;

        if (!options.Value.HasRecipient)
        {
            logger.LogWarning("No caregiver is linked and no fallback recipient is configured; alert {AlertId} was not notified",
                alertId);
            return recipients;
        }

        var fallback = await userRepository.FindByEmailAsync(new Email(options.Value.Email!), cancellationToken);
        if (fallback is null)
            logger.LogWarning("The configured fallback recipient is not registered; alert {AlertId} was not notified",
                alertId);
        else
            recipients.Add(fallback);
        return recipients;
    }
}
