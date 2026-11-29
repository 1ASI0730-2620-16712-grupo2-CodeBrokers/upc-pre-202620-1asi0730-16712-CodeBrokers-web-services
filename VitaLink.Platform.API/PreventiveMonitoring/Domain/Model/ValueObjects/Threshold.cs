using System;

namespace VitaLink.Platform.API.PreventiveMonitoring.Domain.Model.ValueObjects;

/// <summary>
///     Threshold defining the min and max limits for a monitoring rule.
/// </summary>
public sealed record Threshold
{
    public Threshold(decimal? min, decimal? max)
    {
        if (min is null && max is null)
            throw new ArgumentException("At least one limit (min or max) must be defined.");

        if (min.HasValue && max.HasValue && min > max)
            throw new ArgumentException("Minimum threshold cannot be greater than maximum threshold.");

        Min = min;
        Max = max;
    }

    public decimal? Min { get; }
    public decimal? Max { get; }

    /// <summary>
    ///     Whether this range is wider than the other one by at least <paramref name="margin" /> on every side
    ///     the other defines, so equal or almost equal limits are not accepted.
    ///     A missing limit means "no limit" on that side.
    /// </summary>
    public bool ContainsWithMargin(Threshold other, decimal margin)
    {
        ArgumentNullException.ThrowIfNull(other);

        var minCovered = other.Min is null ? Min is null : Min is null || Min.Value <= other.Min.Value - margin;
        var maxCovered = other.Max is null ? Max is null : Max is null || Max.Value >= other.Max.Value + margin;
        return minCovered && maxCovered;
    }

    public bool IsViolatedBy(decimal value)
    {
        if (Min.HasValue && value < Min.Value) return true;
        if (Max.HasValue && value > Max.Value) return true;
        return false;
    }
}