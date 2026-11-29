using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VitaLink.Platform.API.PreventiveMonitoring.Application.CommandServices;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.Errors;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.Aggregates;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.Commands;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.ValueObjects;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Repositories;
using VitaLink.Platform.API.Shared.Application.Model;
using VitaLink.Platform.API.Shared.Domain.Repositories;
using VitaLink.Platform.API.Shared.Domain.Model.ValueObjects;

namespace VitaLink.Platform.API.PreventiveMonitoring.Application.Internal.CommandServices;

/// <summary>
///     Command service implementation for monitoring rules.
/// </summary>
public class MonitoringRuleCommandService : IMonitoringRuleCommandService
{
    /// <summary>
    ///     Minimum difference between the limits of two rules of different severity, so every
    ///     alert band has a useful width.
    /// </summary>
    private const decimal MinimumRangeMargin = 1m;

    private readonly IMonitoringRuleRepository _monitoringRuleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MonitoringRuleCommandService(
        IMonitoringRuleRepository monitoringRuleRepository,
        IUnitOfWork unitOfWork)
    {
        _monitoringRuleRepository = monitoringRuleRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result<MonitoringRule, CreateMonitoringRuleError>> Handle(
        CreateMonitoringRuleCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.OlderAdultId == Guid.Empty)
            return Failure(CreateMonitoringRuleError.InvalidReference);

        if (string.IsNullOrWhiteSpace(command.RecordTypeCode))
            return Failure(CreateMonitoringRuleError.InvalidRecordType);

        if ((command.MinThreshold is null && command.MaxThreshold is null) ||
            command.MinThreshold > command.MaxThreshold)
            return Failure(CreateMonitoringRuleError.InvalidThreshold);

        // A rule of higher severity must cover a wider range than those of lower severity,
        // so the alert bands are continuous: no gaps and no overlaps.
        var newThreshold = new Threshold(command.MinThreshold, command.MaxThreshold);
        var activeRules = await _monitoringRuleRepository.FindActiveByOlderAdultAndTypeAsync(
            command.OlderAdultId, command.RecordTypeCode, cancellationToken);

        foreach (var other in activeRules.Where(r => r.Severity != command.Severity))
        {
            var isNested = SeverityRank(command.Severity) > SeverityRank(other.Severity)
                ? newThreshold.ContainsWithMargin(other.Threshold, MinimumRangeMargin)
                : other.Threshold.ContainsWithMargin(newThreshold, MinimumRangeMargin);

            if (!isNested)
                return Failure(CreateMonitoringRuleError.InvalidRangeNesting);
        }

        var rule = new MonitoringRule(command);
        await _monitoringRuleRepository.AddAsync(rule, cancellationToken);

        try
        {
            await _unitOfWork.CompleteAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               {
                   SqlState: PostgresErrorCodes.UniqueViolation,
                   ConstraintName: "uq_mr_active_rule"
               })
        {
            return Failure(CreateMonitoringRuleError.DuplicateActiveRule);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               {
                   SqlState: PostgresErrorCodes.ForeignKeyViolation,
                   ConstraintName: "f_k_monitoring_rules_record_types_record_type_code"
               })
        {
            // The record type code does not exist in monitoring.record_types.
            return Failure(CreateMonitoringRuleError.InvalidRecordType);
        }

        return new Result<MonitoringRule, CreateMonitoringRuleError>.Success(rule);
    }

    /// <inheritdoc />
    public async Task<bool> Handle(
        DeactivateMonitoringRuleCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.RuleId == Guid.Empty)
            return false;

        var rule = await _monitoringRuleRepository.FindByIdAsync(new MonitoringRuleId(command.RuleId), cancellationToken);
        if (rule is null)
            return false;

        rule.Deactivate();
        _monitoringRuleRepository.Update(rule);
        await _unitOfWork.CompleteAsync(cancellationToken);
        return true;
    }

    private static int SeverityRank(SeverityLevel severity) => severity switch
    {
        SeverityLevel.High => 3,
        SeverityLevel.Medium => 2,
        SeverityLevel.Low => 1,
        _ => 0
    };

    private static Result<MonitoringRule, CreateMonitoringRuleError> Failure(CreateMonitoringRuleError error) =>
        new Result<MonitoringRule, CreateMonitoringRuleError>.Failure(error);
}