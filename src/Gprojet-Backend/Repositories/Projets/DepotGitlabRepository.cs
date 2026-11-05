using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Projets;

internal sealed class DepotGitlabRepository(GpDbContext db) : RepositoryBase<DepotGitlab>(db), IDepotGitlabRepository
{
    public async Task<IReadOnlyList<DepotGitlab>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<DepotGitlab>().AsNoTracking().Where(d => d.ProjetId == projetId).OrderBy(d => d.TypeDepot).ToListAsync(ct);
}
