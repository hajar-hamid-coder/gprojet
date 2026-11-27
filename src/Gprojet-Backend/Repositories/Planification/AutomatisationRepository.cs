using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Planification;

internal sealed class AutomatisationRepository(GpDbContext db) : IAutomatisationRepository
{
    public async Task<IReadOnlyList<RegleAutomatisation>> ListerAsync(Guid projetId, CancellationToken ct = default) =>
        await Regles().AsNoTracking().Where(r => r.ProjetId == projetId).OrderBy(r => r.CreeLe).ThenBy(r => r.Id).ToListAsync(ct);

    public Task<RegleAutomatisation?> ObtenirAsync(Guid projetId, Guid regleId, CancellationToken ct = default) =>
        Regles().FirstOrDefaultAsync(r => r.Id == regleId && r.ProjetId == projetId, ct);

    public async Task<IReadOnlyList<RegleAutomatisation>> ListerActivesAsync(Guid projetId, DeclencheurAutomatisation declencheur, CancellationToken ct = default) =>
        await Regles().AsNoTracking().Where(r => r.ProjetId == projetId && r.EstActive && r.Declencheur == declencheur)
            .OrderBy(r => r.CreeLe).ThenBy(r => r.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<RegleAutomatisation>> ListerActivesTemporellesAsync(CancellationToken ct = default) =>
        await Regles().AsNoTracking()
            .Where(r => r.EstActive && r.Declencheur == DeclencheurAutomatisation.TicketInactif
                        && r.Projet.Statut != StatutProjet.Cloture && r.Projet.Statut != StatutProjet.Archive)
            .OrderBy(r => r.ProjetId).ThenBy(r => r.CreeLe).ThenBy(r => r.Id).ToListAsync(ct);

    public async Task<Projet?> VerrouillerProjetAsync(Guid projetId, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Le verrou du projet n'a de sens que dans la transaction du cas d'usage (IUnitOfWork.ExecuterDansTransactionAsync).");
        }

        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM projet.projet WHERE id = {projetId} FOR UPDATE", ct);
        return await db.Set<Projet>().Include(p => p.MembreProjets).FirstOrDefaultAsync(p => p.Id == projetId, ct);
    }

    public Task<bool> EstStatutDeTicketAsync(Guid statutId, CancellationToken ct = default) =>
        db.Set<StatutWorkflow>().AnyAsync(s => s.Id == statutId && s.Workflow.TypeElement == TypeElementWorkflow.Ticket, ct);

    public Task<bool> MemeWorkflowAsync(Guid statutId, Guid autreStatutId, CancellationToken ct = default) =>
        db.Set<StatutWorkflow>().AnyAsync(s => s.Id == statutId && db.Set<StatutWorkflow>().Any(a => a.Id == autreStatutId && a.WorkflowId == s.WorkflowId), ct);

    public Task<bool> TypeTicketExisteAsync(Guid typeTicketId, CancellationToken ct = default) =>
        db.Set<TypeTicket>().AnyAsync(t => t.Id == typeTicketId, ct);

    // Historique d'audit : une ligne par changement de statut_id (même lecture que SprintRepository.ListerChangementsStatutAsync).
    public async Task<IReadOnlyDictionary<Guid, DateTimeOffset>> DerniersChangementsStatutAsync(IReadOnlyCollection<Guid> ticketIds, CancellationToken ct = default) =>
        await db.Set<Historique>().AsNoTracking()
            .Where(h => h.TypeCible == "ticket" && h.Champ == "statut_id" && h.Action == ActionHistorique.Modification && ticketIds.Contains(h.CibleId))
            .GroupBy(h => h.CibleId).Select(g => new { Id = g.Key, Instant = g.Max(h => h.DateAction) })
            .ToDictionaryAsync(x => x.Id, x => x.Instant, ct);

    public async Task<IReadOnlyDictionary<Guid, CategorieStatut>> CategoriesAsync(IReadOnlyCollection<Guid> statutIds, CancellationToken ct = default) =>
        await db.Set<StatutWorkflow>().AsNoTracking().IgnoreQueryFilters().Where(s => statutIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Categorie, ct);

    public Task<DateTimeOffset?> DerniereReussiteAsync(Guid regleId, Guid ticketId, CancellationToken ct = default) =>
        db.Set<ExecutionAutomatisation>().Where(e => e.RegleId == regleId && e.TicketId == ticketId && e.Resultat == ResultatAutomatisation.Succes)
            .MaxAsync(e => (DateTimeOffset?)e.DateExecution, ct);

    public async Task<IReadOnlyList<ExecutionAutomatisation>> ListerExecutionsAsync(Guid projetId, int limite, CancellationToken ct = default) =>
        await db.Set<ExecutionAutomatisation>().AsNoTracking().Where(e => e.ProjetId == projetId)
            .OrderByDescending(e => e.DateExecution).ThenByDescending(e => e.Id).Take(limite).ToListAsync(ct);

    public void Ajouter(RegleAutomatisation regle) => db.Set<RegleAutomatisation>().Add(regle);

    public void Supprimer(RegleAutomatisation regle) => db.Set<RegleAutomatisation>().Remove(regle);

    public void SupprimerAction(ActionAutomatisation action) => db.Set<ActionAutomatisation>().Remove(action);

    public void AjouterExecution(ExecutionAutomatisation execution) => db.Set<ExecutionAutomatisation>().Add(execution);

    private IQueryable<RegleAutomatisation> Regles() =>
        db.Set<RegleAutomatisation>().Include(r => r.Actions.OrderBy(a => a.Ordre));
}
