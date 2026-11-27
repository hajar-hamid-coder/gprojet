using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Planification;

internal sealed class SprintRepository(GpDbContext db) : ISprintRepository
{
    public async Task<IReadOnlyList<Sprint>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await db.Set<Sprint>().AsNoTracking().Where(s => s.ProjetId == projetId).OrderBy(s => s.Numero).ToListAsync(ct);

    public Task<Sprint?> ObtenirAsync(Guid projetId, Guid sprintId, CancellationToken ct = default) =>
        db.Set<Sprint>().FirstOrDefaultAsync(s => s.Id == sprintId && s.ProjetId == projetId, ct);

    public async Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default) =>
        (await db.Set<Sprint>().IgnoreQueryFilters().Where(s => s.ProjetId == projetId).MaxAsync(s => (int?)s.Numero, ct) ?? 0) + 1;

    public async Task<IReadOnlyDictionary<Guid, (decimal CapaciteJh, decimal Points)>> TotauxAsync(Guid projetId, CancellationToken ct = default)
    {
        var capacites = await db.Set<SprintMembre>().AsNoTracking().Where(m => m.Sprint.ProjetId == projetId)
            .GroupBy(m => m.SprintId).Select(g => new { Id = g.Key, Total = g.Sum(m => m.DisponibiliteJh) }).ToDictionaryAsync(x => x.Id, x => x.Total, ct);
        var points = await db.Set<SprintTicket>().AsNoTracking().Where(t => t.Sprint.ProjetId == projetId)
            .GroupBy(t => t.SprintId).Select(g => new { Id = g.Key, Total = g.Sum(t => t.Points ?? 0m) }).ToDictionaryAsync(x => x.Id, x => x.Total, ct);
        return capacites.Keys.Union(points.Keys).ToDictionary(id => id, id => (capacites.GetValueOrDefault(id), points.GetValueOrDefault(id)));
    }

    public Task<List<SprintMembre>> ListerMembresAsync(Guid sprintId, CancellationToken ct = default) =>
        db.Set<SprintMembre>().Where(m => m.SprintId == sprintId).OrderBy(m => m.AgentId).ToListAsync(ct);

    public Task<List<SprintTicket>> ListerTicketsAsync(Guid sprintId, CancellationToken ct = default) =>
        db.Set<SprintTicket>().Include(t => t.Ticket).ThenInclude(t => t.Statut).Where(t => t.SprintId == sprintId).OrderBy(t => t.Ticket.Numero).ToListAsync(ct);

    public Task<SprintTicket?> ObtenirTicketAsync(Guid sprintId, Guid ticketId, CancellationToken ct = default) =>
        db.Set<SprintTicket>().Include(t => t.Ticket).ThenInclude(t => t.Statut).FirstOrDefaultAsync(t => t.SprintId == sprintId && t.TicketId == ticketId, ct);

    public Task<bool> TicketDansSprintOuvertAsync(Guid ticketId, Guid sprintId, CancellationToken ct = default) =>
        db.Set<SprintTicket>().AnyAsync(t => t.TicketId == ticketId && t.SprintId != sprintId && t.Sprint.Statut != StatutSprint.Termine, ct);

    public Task<bool> ASprintEnCoursAsync(Guid projetId, Guid sprintId, CancellationToken ct = default) =>
        db.Set<Sprint>().AnyAsync(s => s.ProjetId == projetId && s.Id != sprintId && s.Statut == StatutSprint.EnCours, ct);

    public Task<bool> ARecoupementAsync(Guid phaseId, DateOnly debut, DateOnly fin, Guid sprintId, CancellationToken ct = default) =>
        db.Set<Sprint>().AnyAsync(s => s.PhaseId == phaseId && s.Id != sprintId && s.DateDebut <= fin && s.DateFin >= debut, ct);

    public Task<List<VotePoker>> ListerVotesAsync(Guid sprintTicketId, CancellationToken ct = default) =>
        db.Set<VotePoker>().Where(v => v.SprintTicketId == sprintTicketId).OrderBy(v => v.CreeLe).ToListAsync(ct);

    public Task<List<PointRetrospective>> ListerPointsAsync(Guid sprintId, CancellationToken ct = default) =>
        db.Set<PointRetrospective>().Where(p => p.SprintId == sprintId).OrderBy(p => p.CreeLe).ToListAsync(ct);

    public Task<PointRetrospective?> ObtenirPointAsync(Guid sprintId, Guid pointId, CancellationToken ct = default) =>
        db.Set<PointRetrospective>().FirstOrDefaultAsync(p => p.SprintId == sprintId && p.Id == pointId, ct);

    // Historique d'audit : une ligne par changement de statut_id (valeur = Guid au format D).
    public async Task<IReadOnlyList<HistoriqueStatutTicket>> ListerChangementsStatutAsync(IReadOnlyCollection<Guid> ticketIds, CancellationToken ct = default)
    {
        var lignes = await db.Set<Historique>().AsNoTracking()
            .Where(h => h.TypeCible == "ticket" && h.Champ == "statut_id" && h.Action == ActionHistorique.Modification && ticketIds.Contains(h.CibleId) && h.NouvelleValeur != null)
            .OrderBy(h => h.Id).Select(h => new { h.CibleId, h.DateAction, h.NouvelleValeur }).ToListAsync(ct);
        return [.. lignes.Select(h => new HistoriqueStatutTicket(h.CibleId, h.DateAction, Guid.Parse(h.NouvelleValeur!)))];
    }

    public async Task<IReadOnlyDictionary<Guid, CategorieStatut>> CategoriesAsync(IReadOnlyCollection<Guid> statutIds, CancellationToken ct = default) =>
        await db.Set<StatutWorkflow>().AsNoTracking().IgnoreQueryFilters().Where(s => statutIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Categorie, ct);

    public void Ajouter(Sprint sprint) => db.Set<Sprint>().Add(sprint);

    public void Supprimer(Sprint sprint) => db.Set<Sprint>().Remove(sprint);

    public void Ajouter(SprintMembre membre) => db.Set<SprintMembre>().Add(membre);

    public void Supprimer(SprintMembre membre) => db.Set<SprintMembre>().Remove(membre);

    public void Ajouter(SprintTicket ticket) => db.Set<SprintTicket>().Add(ticket);

    public void Supprimer(SprintTicket ticket) => db.Set<SprintTicket>().Remove(ticket);

    public void Ajouter(VotePoker vote) => db.Set<VotePoker>().Add(vote);

    public void Supprimer(VotePoker vote) => db.Set<VotePoker>().Remove(vote);

    public void Ajouter(PointRetrospective point) => db.Set<PointRetrospective>().Add(point);

    public void Supprimer(PointRetrospective point) => db.Set<PointRetrospective>().Remove(point);
}
