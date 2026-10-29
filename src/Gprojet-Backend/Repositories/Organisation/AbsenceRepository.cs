using Gprojet.Backend.Entities.Organisation;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Organisation;

internal sealed class AbsenceRepository(GpDbContext db) : RepositoryBase<Absence>(db), IAbsenceRepository
{
    public Task<Absence?> ObtenirAsync(Guid id, CancellationToken ct = default) =>
        Db.Set<Absence>().Include(a => a.Agent).ThenInclude(a => a.Entite).FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Absence>> ListerAsync(Guid agentId, DateOnly debut, DateOnly fin, CancellationToken ct = default) =>
        await Db.Set<Absence>().AsNoTracking()
            .Where(a => a.AgentId == agentId && a.DateDebut <= fin && a.DateFin >= debut)
            .OrderBy(a => a.DateDebut).ThenBy(a => a.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Absence>> ListerAsync(IReadOnlyCollection<Guid> agentIds, DateOnly debut, DateOnly fin, CancellationToken ct = default) =>
        await Db.Set<Absence>().AsNoTracking()
            .Where(a => agentIds.Contains(a.AgentId) && a.DateDebut <= fin && a.DateFin >= debut)
            .ToListAsync(ct);
}
