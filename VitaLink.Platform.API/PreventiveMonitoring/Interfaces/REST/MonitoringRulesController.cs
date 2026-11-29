using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mime;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.Errors;
using VitaLink.Platform.API.PreventiveMonitoring.Application.CommandServices;
using VitaLink.Platform.API.PreventiveMonitoring.Application.QueryServices;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.Aggregates;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.Commands;
using VitaLink.Platform.API.PreventiveMonitoring.Interfaces.REST.Resources;
using VitaLink.Platform.API.PreventiveMonitoring.Interfaces.REST.Transform;
using VitaLink.Platform.API.PreventiveMonitoring.Resources;
using VitaLink.Platform.API.Shared.Resources;
using VitaLink.Platform.API.Shared.Application.Model;
using VitaLink.Platform.API.IAM.Domain.Model.ValueObjects;
using VitaLink.Platform.API.IAM.Infrastructure.Pipeline.Middleware.Attributes;

namespace VitaLink.Platform.API.PreventiveMonitoring.Interfaces.REST;

/// <summary>
///     Controller for managing monitoring rules.
/// </summary>
[ApiController]
[Authorize]
[Route("[controller]")]
[Produces(MediaTypeNames.Application.Json)]
public class MonitoringRulesController(
    IMonitoringRuleCommandService commandService,
    IMonitoringRuleQueryService queryService,
    IStringLocalizer<PreventiveMonitoringMessages> localizer,
    IStringLocalizer<CommonMessages> commonLocalizer) : ControllerBase
{
    /// <summary>
    ///     Creates an active monitoring rule for an older adult and record type.
    /// </summary>
    [Authorize(UserRole.CareProvider)]
    [HttpPost]
    [ProducesResponseType(typeof(MonitoringRuleResource), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateMonitoringRule([FromBody] CreateMonitoringRuleResource resource,
        CancellationToken cancellationToken)
    {
        var command = CreateMonitoringRuleCommandFromResourceAssembler.ToCommandFromResource(resource);
        var result = await commandService.Handle(command, cancellationToken);

        return result switch
        {
            Result<MonitoringRule, CreateMonitoringRuleError>.Success success =>
                StatusCode(StatusCodes.Status201Created,
                    MonitoringRuleResourceFromEntityAssembler.ToResourceFromEntity(success.Value)),
            Result<MonitoringRule, CreateMonitoringRuleError>.Failure { Error: CreateMonitoringRuleError.InvalidReference } =>
                Problem(statusCode: StatusCodes.Status400BadRequest,
                    title: localizer["MonitoringRuleInvalidReference"].Value),
            Result<MonitoringRule, CreateMonitoringRuleError>.Failure { Error: CreateMonitoringRuleError.InvalidRecordType } =>
                Problem(statusCode: StatusCodes.Status400BadRequest,
                    title: localizer["MonitoringRuleInvalidRecordType"].Value),
            Result<MonitoringRule, CreateMonitoringRuleError>.Failure { Error: CreateMonitoringRuleError.InvalidThreshold } =>
                Problem(statusCode: StatusCodes.Status400BadRequest,
                    title: localizer["MonitoringRuleInvalidThreshold"].Value),
            Result<MonitoringRule, CreateMonitoringRuleError>.Failure { Error: CreateMonitoringRuleError.DuplicateActiveRule } =>
                Problem(statusCode: StatusCodes.Status409Conflict,
                    title: localizer["MonitoringRuleDuplicateActive"].Value),
            Result<MonitoringRule, CreateMonitoringRuleError>.Failure { Error: CreateMonitoringRuleError.InvalidRangeNesting } =>
                Problem(statusCode: StatusCodes.Status400BadRequest,
                    title: localizer["MonitoringRuleInvalidNesting"].Value),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError,
                title: commonLocalizer["UnexpectedServerError"].Value,
                detail: commonLocalizer["UnexpectedErrorProcessingRequest"].Value)
        };
    }

    /// <summary>
    ///     Removes a monitoring rule. The rule is deactivated and kept for history.
    /// </summary>
    [Authorize(UserRole.CareProvider)]
    [HttpDelete("{ruleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMonitoringRule(Guid ruleId, CancellationToken cancellationToken)
    {
        var removed = await commandService.Handle(new DeactivateMonitoringRuleCommand(ruleId), cancellationToken);

        return removed
            ? NoContent()
            : Problem(statusCode: StatusCodes.Status404NotFound,
                title: localizer["MonitoringRuleNotFound"].Value);
    }

    /// <summary>
    ///     Lists the monitoring rules of an older adult.
    /// </summary>
    [HttpGet("older-adult/{olderAdultId:guid}")]
    [ProducesResponseType(typeof(IEnumerable<MonitoringRuleResource>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRulesByOlderAdult(Guid olderAdultId, CancellationToken cancellationToken)
    {
        var rules = await queryService.Handle(olderAdultId, cancellationToken);
        var resources = rules.Select(MonitoringRuleResourceFromEntityAssembler.ToResourceFromEntity);
        return Ok(resources);
    }
}