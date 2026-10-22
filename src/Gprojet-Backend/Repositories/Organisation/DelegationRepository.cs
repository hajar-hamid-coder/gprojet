using Gprojet.Backend.Entities.Organisation;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Organisation;

internal sealed class DelegationRepository(GpDbContext db) : RepositoryBase<Delegation>(db), IDelegationRepository
{
    public async Task<IReadOnlyList<Delegation>> ListerAsync(Guid agentId, CancellationToken ct = default) =>
        await Db.Set<Delegation>().AsNoTracking().Include(d => d.Delegant).Include(d => d.Delegataire).Include(d => d.Entite)
            .Where(d => d.DelegantId == agentId || d.DelegataireId == agentId)
            .OrderByDescending(d => d.DateDebut).ThenBy(d => d.Id)
            .ToListAsync(ct);

    public Task<Delegation?> ObtenirAvecLibellesAsync(Guid id, CancellationToken ct = default) =>
        Db.Set<Delegation>().AsNoTracking().Include(d => d.Delegant).Include(d => d.Delegataire).Include(d => d.Entite)
            .FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<Delegation>> ListerActivesRecuesAsync(Guid delegataireId, DateOnly jour, CancellationToken ct = default) =>
        await Db.Set<Delegation>().AsNoTracking().Include(d => d.Entite)
            .Where(DelegationsActives.Recues(delegataireId, jour))
            .ToListAsync(ct);

    public Task<bool> ExisteActiveRecueAsync(Guid delegataireId, DateOnly jour, CancellationToken ct = default) =>
        Db.Set<Delegation>().AnyAsync(DelegationsActives.Recues(delegataireId, jour), ct);
}
