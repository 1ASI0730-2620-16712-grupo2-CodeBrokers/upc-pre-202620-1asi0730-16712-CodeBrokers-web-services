using VitaLink.Platform.API.ElderCare.Application.QueryServices;
using VitaLink.Platform.API.ElderCare.Domain.Model.Aggregates;
using VitaLink.Platform.API.ElderCare.Domain.Model.Queries;
using VitaLink.Platform.API.ElderCare.Domain.Model.ValueObjects;
using VitaLink.Platform.API.ElderCare.Domain.Repositories;

namespace VitaLink.Platform.API.ElderCare.Application.Internal.QueryServices;

/// <summary>
///     Handles the queries of older adults.
/// </summary>
public class OlderAdultQueryService(
    IOlderAdultRepository olderAdultRepository,
    ICareProviderRepository careProviderRepository,
    IFamilyCaregiverLinkRepository familyCaregiverLinkRepository) : IOlderAdultQueryService
{
    public async Task<IReadOnlyList<OlderAdult>> Handle(
        GetOlderAdultsQuery query,
        CancellationToken cancellationToken = default)
    {
        switch (query.Viewer)
        {
            case PatientViewer.CareProvider:
            {
                // The care provider sees the older adults assigned to them.
                var provider = await careProviderRepository.FindByUserIdAsync(query.ViewerUserId, cancellationToken);
                if (provider is null) return [];

                return await olderAdultRepository.SearchAsync(
                    query.Search,
                    provider.Id.Value,
                    query.IsMonitoringActive,
                    cancellationToken);
            }
            case PatientViewer.FamilyCaregiver:
            {
                // The family caregiver sees the older adults linked to them.
                var linkedIds = (await familyCaregiverLinkRepository.FindOlderAdultIdsByUserIdAsync(
                    query.ViewerUserId,
                    cancellationToken)).ToHashSet();
                if (linkedIds.Count == 0) return [];

                var olderAdults = await olderAdultRepository.SearchAsync(
                    query.Search,
                    null,
                    query.IsMonitoringActive,
                    cancellationToken);

                return olderAdults.Where(olderAdult => linkedIds.Contains(olderAdult.Id.Value)).ToList();
            }
            case PatientViewer.OlderAdult:
            {
                // The older adult sees only their own record.
                var own = await olderAdultRepository.FindByUserIdAsync(query.ViewerUserId, cancellationToken);
                return own is null ? [] : [own];
            }
            default:
                return [];
        }
    }

    public async Task<OlderAdult?> Handle(
        GetOlderAdultByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var olderAdult = await olderAdultRepository.FindByIdAsync(
            new OlderAdultId(query.OlderAdultId),
            cancellationToken);
        if (olderAdult is null) return null;

        // Outside the user's scope it is treated as not found, so its existence is not revealed.
        return await CanViewAsync(olderAdult, query.ViewerUserId, query.Viewer, cancellationToken)
            ? olderAdult
            : null;
    }

    // Applies the same rules as the list: assigned, linked or own record.
    private async Task<bool> CanViewAsync(
        OlderAdult olderAdult,
        Guid viewerUserId,
        PatientViewer viewer,
        CancellationToken cancellationToken)
    {
        switch (viewer)
        {
            case PatientViewer.CareProvider:
            {
                var provider = await careProviderRepository.FindByUserIdAsync(viewerUserId, cancellationToken);
                return provider is not null && olderAdult.AssignedProviderId == provider.Id.Value;
            }
            case PatientViewer.FamilyCaregiver:
            {
                var linkedIds = await familyCaregiverLinkRepository.FindOlderAdultIdsByUserIdAsync(
                    viewerUserId,
                    cancellationToken);
                return linkedIds.Contains(olderAdult.Id.Value);
            }
            case PatientViewer.OlderAdult:
                return olderAdult.UserId == viewerUserId;
            default:
                return false;
        }
    }
}
