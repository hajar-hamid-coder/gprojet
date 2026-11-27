using Gprojet.Backend.Entities.Commun;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Commun;

internal sealed class JetonRepository(GpDbContext db) : RepositoryBase<JetonAcces>(db), IJetonRepository
{
    public Task<JetonAcces?> ObtenirAsync(Guid agentId, Guid jetonId, CancellationToken ct = default) =>
        Db.Set<JetonAcces>().FirstOrDefaultAsync(j => j.Id == jetonId && j.AgentId == agentId, ct);

    public Task<JetonAcces?> ObtenirParEmpreinteAsync(string empreinte, CancellationToken ct = default) =>
        Db.Set<JetonAcces>().AsNoTracking().Include(j => j.Agent).FirstOrDefaultAsync(j => j.Empreinte == empreinte, ct);

    public async Task<IReadOnlyList<JetonAcces>> ListerDeAgentAsync(Guid agentId, CancellationToken ct = default) =>
        await Db.Set<JetonAcces>().AsNoTracking().Where(j => j.AgentId == agentId).OrderByDescending(j => j.CreeLe).ThenBy(j => j.Id).ToListAsync(ct);

    public Task<int> CompterActifsAsync(Guid agentId, DateTimeOffset maintenant, CancellationToken ct = default) =>
        Db.Set<JetonAcces>().CountAsync(j => j.AgentId == agentId && j.RevoqueLe == null && j.ExpireLe > maintenant, ct);
}
