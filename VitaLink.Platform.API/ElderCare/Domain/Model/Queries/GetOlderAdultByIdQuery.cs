using VitaLink.Platform.API.ElderCare.Domain.Model.ValueObjects;

namespace VitaLink.Platform.API.ElderCare.Domain.Model.Queries;

/// <summary>
///     Query to get one older adult, only when the user who asks can see it.
/// </summary>
/// <param name="OlderAdultId">Identifier of the older adult.</param>
/// <param name="ViewerUserId">User id of who is asking.</param>
/// <param name="Viewer">Role of who is asking.</param>
public sealed record GetOlderAdultByIdQuery(
    Guid OlderAdultId,
    Guid ViewerUserId,
    PatientViewer Viewer);
