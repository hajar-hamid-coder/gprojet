using Gprojet.Backend.Entities.Organisation;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Organisation;

internal sealed class EntiteOrganisationnelleRepository(GpDbContext db) : RepositoryBase<EntiteOrganisationnelle>(db), IEntiteOrganisationnelleRepository
{
    public Task<EntiteOrganisationnelle?> ObtenirDirigeeAsync(Guid agentId, CancellationToken ct = default) =>
        Db.Set<EntiteOrganisationnelle>().AsNoTracking().FirstOrDefaultAsync(e => e.ResponsableId == agentId && e.Actif, ct);

    public async Task<IReadOnlyList<EntiteOrganisationnelle>> ListerDelegueesAsync(Guid delegataireId, DateOnly jour, CancellationToken ct = default) =>
        await Db.Set<Delegation>().AsNoTracking()
            .Where(d => d.DelegataireId == delegataireId && d.DateDebut <= jour && d.DateFin >= jour
                        && d.Entite.Actif && d.Entite.ResponsableId == d.DelegantId)
            .Select(d => d.Entite)
            .ToListAsync(ct);
}
