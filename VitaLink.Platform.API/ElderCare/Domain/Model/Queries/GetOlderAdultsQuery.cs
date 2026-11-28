using VitaLink.Platform.API.ElderCare.Domain.Model.ValueObjects;

namespace VitaLink.Platform.API.ElderCare.Domain.Model.Queries;

/// <summary>
///     Query to list and search the older adults that a user can see.
/// </summary>
/// <param name="ViewerUserId">User id of who is asking.</param>
/// <param name="Viewer">Role of who is asking; decides which older adults are returned.</param>
/// <param name="Search">Text contained in the full name.</param>
/// <param name="IsMonitoringActive">Only those with the monitoring active or inactive.</param>
public sealed record GetOlderAdultsQuery(
    Guid ViewerUserId,
    PatientViewer Viewer,
    string? Search,
    bool? IsMonitoringActive);
