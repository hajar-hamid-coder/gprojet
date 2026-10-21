using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Organisation;

internal sealed class CompetenceRepository(GpDbContext db) : RepositoryBase<Competence>(db), ICompetenceRepository
{
    public Task<PageResultat<Competence>> ListerAsync(PageRequete page, CancellationToken ct = default) => PageAsync(page, null, ct);

    public async Task<IReadOnlyList<Competence>> ListerToutesAsync(CancellationToken ct = default) =>
        await Db.Set<Competence>().AsNoTracking().OrderBy(c => c.Libelle).ThenBy(c => c.Id).ToListAsync(ct);
}
