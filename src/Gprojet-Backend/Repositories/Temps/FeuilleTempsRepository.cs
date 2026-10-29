using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Temps;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Temps;

internal sealed class FeuilleTempsRepository(GpDbContext db) : RepositoryBase<FeuilleTemps>(db), IFeuilleTempsRepository
{
    public Task<FeuilleTemps?> ObtenirAvecSaisiesAsync(Guid agentId, DateOnly semaine, CancellationToken ct = default) =>
        Db.Set<FeuilleTemps>().AsNoTracking()
            .Include(f => f.SaisieTemps.OrderBy(s => s.DateSaisie).ThenBy(s => s.Id))
            .FirstOrDefaultAsync(f => f.AgentId == agentId && f.SemaineDebut == semaine, ct);

    public async Task<FeuilleTemps?> VerrouillerAsync(Guid agentId, DateOnly semaine, CancellationToken ct = default)
    {
        if (Db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Le verrou de feuille n'a de sens que dans la transaction du cas d'usage (IUnitOfWork.ExecuterDansTransactionAsync).");
        }

        // Verrou consultatif et non FOR UPDATE : il couvre aussi la première saisie, quand la feuille n'existe pas encore.
        var cle = $"feuille-temps:{agentId}:{semaine:yyyy-MM-dd}";
        await Db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({cle}, 0))", ct);
        return await Db.Set<FeuilleTemps>().FirstOrDefaultAsync(f => f.AgentId == agentId && f.SemaineDebut == semaine, ct);
    }

    public async Task<SaisieTemps?> ObtenirVerrouilleeAsync(Guid saisieId, Guid agentId, CancellationToken ct = default)
    {
        var semaine = await Db.Set<SaisieTemps>().AsNoTracking().Where(s => s.Id == saisieId && s.AgentId == agentId)
            .Select(s => (DateOnly?)s.Feuille.SemaineDebut).FirstOrDefaultAsync(ct);
        if (semaine is null)
        {
            return null;
        }

        await VerrouillerAsync(agentId, semaine.Value, ct);
        return await Db.Set<SaisieTemps>().Include(s => s.Feuille).FirstOrDefaultAsync(s => s.Id == saisieId && s.AgentId == agentId, ct);
    }

    public async Task<decimal> TotalJourAsync(Guid agentId, DateOnly jour, Guid? sauf, CancellationToken ct = default) =>
        await Db.Set<SaisieTemps>().Where(s => s.AgentId == agentId && s.DateSaisie == jour && s.Id != sauf).SumAsync(s => s.DureeH, ct);

    public Task<Tache?> ObtenirTacheAsync(Guid tacheId, Perimetre perimetre, CancellationToken ct = default) =>
        Db.Set<Tache>().AsNoTracking().DansPerimetre(perimetre).Include(t => t.Projet).FirstOrDefaultAsync(t => t.Id == tacheId, ct);

    public Task<Ticket?> ObtenirTicketAsync(Guid ticketId, Perimetre perimetre, CancellationToken ct = default) =>
        Db.Set<Ticket>().AsNoTracking().DansPerimetre(perimetre).FirstOrDefaultAsync(t => t.Id == ticketId, ct);

    public async Task<bool> EstMembreAsync(Guid projetId, Guid agentId, DateOnly jour, CancellationToken ct = default) =>
        await Db.Set<MembreProjet>().AnyAsync(m => m.ProjetId == projetId && m.AgentId == agentId
            && (m.DateDebut == null || m.DateDebut <= jour) && (m.DateFin == null || m.DateFin >= jour), ct);

    public void AjouterSaisie(SaisieTemps saisie) => Db.Set<SaisieTemps>().Add(saisie);

    public void SupprimerSaisie(SaisieTemps saisie) => Db.Set<SaisieTemps>().Remove(saisie);

    public void AppliquerVersionAttendue(SaisieTemps saisie, uint version) =>
        Db.Entry(saisie).Property(e => e.VersionLigne).OriginalValue = version;
}
