using System.Threading;
using System.Threading.Tasks;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.Errors;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.Aggregates;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.Commands;
using VitaLink.Platform.API.Shared.Application.Model;

namespace VitaLink.Platform.API.PreventiveMonitoring.Application.CommandServices;

/// <summary>
///     Command service interface for monitoring rules.
/// </summary>
public interface IMonitoringRuleCommandService
{
    /// <summary>
    ///     Creates a monitoring rule.
    /// </summary>
    /// <param name="command">The rule to create.</param>
    /// <param name="cancellationToken">Token to cancel the asynchronous operation.</param>
    /// <returns>The created rule or an expected business error.</returns>
    Task<Result<MonitoringRule, CreateMonitoringRuleError>> Handle(
        CreateMonitoringRuleCommand command,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Deactivates a monitoring rule so it no longer applies. The rule is kept for history.
    /// </summary>
    /// <param name="command">The rule to deactivate.</param>
    /// <param name="cancellationToken">Token to cancel the asynchronous operation.</param>
    /// <returns><c>true</c> if the rule was found and deactivated; otherwise, <c>false</c>.</returns>
    Task<bool> Handle(
        DeactivateMonitoringRuleCommand command,
        CancellationToken cancellationToken = default);
}