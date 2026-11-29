using Microsoft.EntityFrameworkCore;
using VitaLink.Platform.API.ElderCare.Domain.Model.Aggregates;
using VitaLink.Platform.API.ElderCare.Domain.Repositories;
using VitaLink.Platform.API.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;
using VitaLink.Platform.API.Shared.Infrastructure.Persistence.EntityFrameworkCore.Repositories;

namespace VitaLink.Platform.API.ElderCare.Infrastructure.Persistence.EntityFrameworkCore.Repositories;

/// <summary>
///     EF Core repository for the family caregiver links.
/// </summary>
public class FamilyCaregiverLinkRepository(AppDbContext context)
    : BaseRepository<FamilyCaregiverLink, Guid>(context),
        IFamilyCaregiverLinkRepository
{
    public async Task<IReadOnlyList<Guid>> FindOlderAdultIdsByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await Context.Set<FamilyCaregiverLink>()
            .Where(link => link.UserId == userId)
            .Select(link => link.OlderAdultId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> FindUserIdsByOlderAdultIdAsync(
        Guid olderAdultId,
        CancellationToken cancellationToken = default)
    {
        return await Context.Set<FamilyCaregiverLink>()
            .Where(link => link.OlderAdultId == olderAdultId)
            .Select(link => link.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
