namespace VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.Errors;

/// <summary>
///     Expected business errors when creating a monitoring rule.
/// </summary>
public enum CreateMonitoringRuleError
{
    /// <summary>
    ///     The older adult identifier is empty.
    /// </summary>
    InvalidReference,

    /// <summary>
    ///     The record type is empty or does not exist.
    /// </summary>
    InvalidRecordType,

    /// <summary>
    ///     No limit is defined, or the minimum is greater than the maximum.
    /// </summary>
    InvalidThreshold,

    /// <summary>
    ///     An active rule already exists for the older adult, record type and severity.
    /// </summary>
    DuplicateActiveRule,

    /// <summary>
    ///     A rule of higher severity must cover a wider range than the rules of lower severity
    ///     of the same older adult and record type.
    /// </summary>
    InvalidRangeNesting
}