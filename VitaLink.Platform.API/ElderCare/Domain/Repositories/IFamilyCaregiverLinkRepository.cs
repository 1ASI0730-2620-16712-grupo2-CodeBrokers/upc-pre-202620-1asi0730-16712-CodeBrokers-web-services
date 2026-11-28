using VitaLink.Platform.API.ElderCare.Domain.Model.Aggregates;
using VitaLink.Platform.API.Shared.Domain.Repositories;

namespace VitaLink.Platform.API.ElderCare.Domain.Repositories;

public interface IFamilyCaregiverLinkRepository
    : IBaseRepository<FamilyCaregiverLink, Guid>
{
    /// <summary>
    ///     Gets the ids of the older adults linked to a family caregiver.
    /// </summary>
    /// <param name="userId">User id of the family caregiver.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IReadOnlyList<Guid>> FindOlderAdultIdsByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
