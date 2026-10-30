using Gprojet.Backend.Entities.Commun;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Commun;

internal sealed class AbonnementRepository(GpDbContext db) : RepositoryBase<Abonnement>(db), IAbonnementRepository
{
    public Task<Abonnement?> ObtenirAsync(Guid agentId, TypeCibleCommentaire type, Guid cibleId, CancellationToken ct = default) =>
        Db.Set<Abonnement>().FirstOrDefaultAsync(a => a.AgentId == agentId && a.TypeCible == type && a.CibleId == cibleId, ct);

    public async Task<IReadOnlyList<Abonnement>> ListerDeAgentAsync(Guid agentId, CancellationToken ct = default) =>
        await Db.Set<Abonnement>().AsNoTracking().Where(a => a.AgentId == agentId).OrderByDescending(a => a.CreeLe).ThenBy(a => a.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> ListerAbonnesActifsAsync(TypeCibleCommentaire type, Guid cibleId, CancellationToken ct = default) =>
        await Db.Set<Abonnement>().AsNoTracking().Where(a => a.TypeCible == type && a.CibleId == cibleId && a.Agent.Actif).Select(a => a.AgentId).ToListAsync(ct);
}
