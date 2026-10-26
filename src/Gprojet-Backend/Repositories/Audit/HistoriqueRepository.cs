using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Organisation;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Audit;

internal sealed class HistoriqueRepository(GpDbContext db) : IHistoriqueRepository
{
    public async Task<IReadOnlyList<IHistoriqueRepository.Lu>> ListerProjetAsync(Guid projetId, int limite, CancellationToken ct = default) =>
        await (from h in db.Set<Historique>().AsNoTracking()
               where h.TypeCible == "projet" && h.CibleId == projetId
               orderby h.Id descending
               join a in db.Set<Agent>().AsNoTracking() on h.AgentId equals a.Id into auteurs
               from a in auteurs.DefaultIfEmpty()
               select new IHistoriqueRepository.Lu(h, a == null ? null : a.Prenom + " " + a.Nom))
            .Take(limite).ToListAsync(ct);
}
