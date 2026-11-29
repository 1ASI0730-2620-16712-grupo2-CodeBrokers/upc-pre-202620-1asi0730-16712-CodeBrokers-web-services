using System;

namespace VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.Commands;

/// <summary>
///     Command to deactivate (remove) a monitoring rule.
/// </summary>
public record DeactivateMonitoringRuleCommand(Guid RuleId);
