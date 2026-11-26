using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Temps;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Planification;

internal sealed class TicketRepository(GpDbContext db) : RepositoryBase<Ticket>(db), ITicketRepository
{
    public async Task<IReadOnlyList<Ticket>> ListerAsync(Guid projetId, Guid? tacheId, CancellationToken ct = default) =>
        await Db.Set<Ticket>().AsNoTracking().Where(t => t.ProjetId == projetId && (tacheId == null || t.TacheId == tacheId))
            .OrderBy(t => t.Tache.CodeWbs).ThenBy(t => t.Rang).ThenBy(t => t.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<Ticket>> ListerOuvertsDeLAssigneAsync(Guid agentId, Perimetre perimetre, CancellationToken ct = default) =>
        await Db.Set<Ticket>().AsNoTracking().DansPerimetre(perimetre)
            .Where(t => t.AssigneId == agentId && t.Statut.Categorie != CategorieStatut.Termine)
            .OrderBy(t => t.Numero).ThenBy(t => t.Id).ToListAsync(ct);

    public Task<Ticket?> ObtenirAsync(Guid projetId, Guid ticketId, CancellationToken ct = default) =>
        Db.Set<Ticket>().FirstOrDefaultAsync(t => t.Id == ticketId && t.ProjetId == projetId, ct);

    public Task<List<Ticket>> ListerSuivisDeLaTacheAsync(Guid tacheId, CancellationToken ct = default) =>
        Db.Set<Ticket>().Where(t => t.TacheId == tacheId).OrderBy(t => t.Rang).ThenBy(t => t.Id).ToListAsync(ct);

    public async Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default)
    {
        if (Db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Le numéro doit être obtenu dans la transaction du cas d'usage (IUnitOfWork.ExecuterDansTransactionAsync).");
        }

        // SQL brut : le compteur n'est jamais relu puis réécrit côté application (pas de MAX+1).
        var numeros = await Db.Database.SqlQuery<int>($"""
            UPDATE projet.projet SET prochain_numero_ticket = prochain_numero_ticket + 1
            WHERE id = {projetId} RETURNING prochain_numero_ticket - 1 AS "Value"
            """).ToListAsync(ct);
        return numeros.Single();
    }

    public Task<Ticket?> ObtenirParNumeroAsync(string numero, Perimetre perimetre, CancellationToken ct = default) =>
        Db.Set<Ticket>().AsNoTracking().DansPerimetre(perimetre).FirstOrDefaultAsync(t => t.Numero == numero, ct);

    public async Task<Guid?> StatutIdParCodeAsync(Guid statutId, string code, CancellationToken ct = default) =>
        await Db.Set<StatutWorkflow>().AsNoTracking()
            .Where(s => s.Code == code && s.WorkflowId == Db.Set<StatutWorkflow>().Where(x => x.Id == statutId).Select(x => x.WorkflowId).FirstOrDefault())
            .Select(s => (Guid?)s.Id).FirstOrDefaultAsync(ct);

    public Task<TypeTicket?> ObtenirTypeParCodeAsync(string code, CancellationToken ct = default) =>
        Db.Set<TypeTicket>().AsNoTracking().FirstOrDefaultAsync(t => t.Code == code && t.Actif, ct);

    public Task<TypeTicket?> ObtenirTypeAsync(Guid typeTicketId, CancellationToken ct = default) =>
        Db.Set<TypeTicket>().AsNoTracking().FirstOrDefaultAsync(t => t.Id == typeTicketId, ct);

    public async Task<Guid?> StatutInitialIdAsync(Guid workflowId, CancellationToken ct = default) =>
        await Db.Set<StatutWorkflow>().AsNoTracking().Where(s => s.WorkflowId == workflowId && s.EstInitial)
            .Select(s => (Guid?)s.Id).FirstOrDefaultAsync(ct);

    public Task<bool> ATempsSaisiAsync(Guid ticketId, CancellationToken ct = default) =>
        Db.Set<SaisieTemps>().AnyAsync(s => s.TicketId == ticketId, ct);

    public async Task<IReadOnlyList<Ticket>> ListerBloquantsOuvertsAsync(Guid tacheId, CancellationToken ct = default) =>
        await Db.Set<Ticket>().AsNoTracking().Where(t => t.TacheId == tacheId && t.EstBloquant && t.Statut.Categorie != CategorieStatut.Termine)
            .OrderBy(t => t.Numero).ToListAsync(ct);

    public async Task<IReadOnlyList<TicketAvancement>> ListerPourAvancementAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<Ticket>().AsNoTracking().Where(t => t.ProjetId == projetId)
            .Select(t => new TicketAvancement(t.TacheId, t.EstimationH, t.ResteAFaireH, t.Statut.Categorie == CategorieStatut.Termine)).ToListAsync(ct);

    public async Task<IReadOnlyList<LienTicket>> ListerLiensAsync(Guid ticketId, CancellationToken ct = default) =>
        await Db.Set<LienTicket>().AsNoTracking().Where(l => l.SourceId == ticketId || l.CibleId == ticketId)
            .OrderBy(l => l.CreeLe).ThenBy(l => l.Id).ToListAsync(ct);

    public Task<LienTicket?> ObtenirLienAsync(Guid ticketId, Guid lienId, CancellationToken ct = default) =>
        Db.Set<LienTicket>().FirstOrDefaultAsync(l => l.Id == lienId && (l.SourceId == ticketId || l.CibleId == ticketId), ct);

    public Task<bool> LienExisteAsync(Guid sourceId, Guid cibleId, TypeLienTicket type, CancellationToken ct = default) =>
        Db.Set<LienTicket>().AnyAsync(l => l.SourceId == sourceId && l.CibleId == cibleId && l.TypeLien == type, ct);

    public void AjouterLien(LienTicket lien) => Db.Set<LienTicket>().Add(lien);

    public void SupprimerLien(LienTicket lien) => Db.Set<LienTicket>().Remove(lien);

    public void AppliquerVersionAttendue(Ticket ticket, uint version) =>
        Db.Entry(ticket).Property(e => e.VersionLigne).OriginalValue = version;
}
