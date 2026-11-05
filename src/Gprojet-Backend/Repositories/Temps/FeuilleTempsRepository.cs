using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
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

    public Task<bool> SaisieGitlabExisteAsync(Guid agentId, string reference, CancellationToken ct = default) =>
        Db.Set<SaisieTemps>().AnyAsync(s => s.AgentId == agentId && s.Source == SourceSaisie.Gitlab && s.ReferenceGitlab == reference, ct);

    public Task<Ticket?> ObtenirTicketAsync(Guid ticketId, Perimetre perimetre, CancellationToken ct = default) =>
        Db.Set<Ticket>().AsNoTracking().DansPerimetre(perimetre).FirstOrDefaultAsync(t => t.Id == ticketId, ct);

    public async Task<bool> EstMembreAsync(Guid projetId, Guid agentId, DateOnly jour, CancellationToken ct = default) =>
        await Db.Set<MembreProjet>().AnyAsync(m => m.ProjetId == projetId && m.AgentId == agentId
            && (m.DateDebut == null || m.DateDebut <= jour) && (m.DateFin == null || m.DateFin >= jour), ct);

    public Task<FeuilleTemps?> ObtenirAvecSaisiesAsync(Guid feuilleId, CancellationToken ct = default) =>
        Db.Set<FeuilleTemps>().AsNoTracking()
            .Include(f => f.SaisieTemps.OrderBy(s => s.DateSaisie).ThenBy(s => s.Id))
            .FirstOrDefaultAsync(f => f.Id == feuilleId, ct);

    public async Task<FeuilleTemps?> VerrouillerParIdAsync(Guid feuilleId, CancellationToken ct = default)
    {
        var cle = await Db.Set<FeuilleTemps>().AsNoTracking().Where(f => f.Id == feuilleId)
            .Select(f => new { f.AgentId, f.SemaineDebut }).FirstOrDefaultAsync(ct);
        return cle is null ? null : await VerrouillerAsync(cle.AgentId, cle.SemaineDebut, ct);
    }

    public Task<bool> ASaisieAsync(Guid feuilleId, CancellationToken ct = default) =>
        Db.Set<SaisieTemps>().AnyAsync(s => s.FeuilleId == feuilleId, ct);

    public Task<EntiteOrganisationnelle?> ObtenirEntiteDeRattachementAsync(Guid agentId, DateOnly semaine, CancellationToken ct = default)
    {
        var dimanche = semaine.AddDays(6);
        return Db.Set<Rattachement>().AsNoTracking()
            .Where(r => r.AgentId == agentId && r.DateDebut <= dimanche && (r.DateFin == null || r.DateFin >= semaine))
            .OrderBy(r => r.DateDebut).Select(r => r.Entite).FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<FeuilleAValider>> ListerAValiderAsync(IReadOnlyList<string> chemins, Guid sauf, CancellationToken ct = default) =>
        await (from fe in FeuillesSous(chemins)
               join f in Db.Set<FeuilleTemps>() on fe.FeuilleId equals f.Id
               where f.Statut == StatutFeuilleTemps.Soumise && f.AgentId != sauf
               orderby f.SemaineDebut, f.Agent.Nom, f.Agent.Prenom, f.Id
               select new FeuilleAValider(f.Id, f.AgentId, f.Agent.Nom + " " + f.Agent.Prenom, f.SemaineDebut, f.DateSoumission, f.ValideurId,
                   f.SaisieTemps.Sum(s => s.DureeH)))
            .AsNoTracking().ToListAsync(ct);

    public async Task<IReadOnlyList<FeuilleTemps>> ListerValideesAsync(IReadOnlyList<string> chemins, DateOnly premierLundi, DateOnly dernierLundi, CancellationToken ct = default) =>
        await (from fe in FeuillesSous(chemins)
               join f in Db.Set<FeuilleTemps>() on fe.FeuilleId equals f.Id
               where f.Statut == StatutFeuilleTemps.Validee && f.SemaineDebut >= premierLundi && f.SemaineDebut <= dernierLundi
               select f)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<LigneConsolidationTemps>> ConsoliderAsync(IReadOnlyList<string> chemins, DateOnly debut, DateOnly fin, CancellationToken ct = default) =>
        await (from fe in FeuillesSous(chemins)
               join s in Db.Set<SaisieTemps>() on fe.FeuilleId equals s.FeuilleId
               join e in Db.Set<EntiteOrganisationnelle>() on fe.EntiteId equals e.Id
               where (s.Feuille.Statut == StatutFeuilleTemps.Validee || s.Feuille.Statut == StatutFeuilleTemps.Verrouillee)
                     && s.DateSaisie >= debut && s.DateSaisie <= fin
               group s.DureeH by new
               {
                   s.AgentId,
                   s.Agent.Nom,
                   s.Agent.Prenom,
                   EntiteId = e.Id,
                   e.Libelle,
                   s.ProjetId,
                   ProjetCode = s.Projet!.Code,
                   s.CategorieId,
                   CategorieLibelle = s.Categorie.Libelle,
               } into g
               orderby g.Key.Libelle, g.Key.Nom, g.Key.Prenom, g.Key.AgentId, g.Key.ProjetCode, g.Key.CategorieLibelle
               select new LigneConsolidationTemps(g.Key.AgentId, g.Key.Nom + " " + g.Key.Prenom, g.Key.EntiteId, g.Key.Libelle,
                   g.Key.ProjetId, g.Key.ProjetCode, g.Key.CategorieId, g.Key.CategorieLibelle, g.Sum()))
            .AsNoTracking().ToListAsync(ct);

    /// <summary>
    /// Feuilles dont l'entité de rattachement de la semaine (même règle que <see cref="ObtenirEntiteDeRattachementAsync"/>) est sous un des
    /// chemins. SQL pour le LATERAL et « &lt;@ ANY », composé ensuite en LINQ.
    /// </summary>
    private IQueryable<FeuilleEntite> FeuillesSous(IReadOnlyList<string> chemins)
    {
        var racines = chemins.ToArray();
        return Db.Database.SqlQuery<FeuilleEntite>($"""
            SELECT f.id AS "FeuilleId", ra.entite_id AS "EntiteId"
            FROM temps.feuille_temps f
            CROSS JOIN LATERAL (
                SELECT r.entite_id, e.chemin
                FROM org.rattachement r
                JOIN org.entite_organisationnelle e ON e.id = r.entite_id AND NOT e.est_supprime
                WHERE r.agent_id = f.agent_id AND NOT r.est_supprime
                  AND r.date_debut <= f.semaine_debut + 6 AND (r.date_fin IS NULL OR r.date_fin >= f.semaine_debut)
                ORDER BY r.date_debut
                LIMIT 1) ra
            WHERE NOT f.est_supprime AND ra.chemin <@ ANY ({racines}::ltree[])
            """);
    }

    public void AjouterSaisie(SaisieTemps saisie) => Db.Set<SaisieTemps>().Add(saisie);

    public void SupprimerSaisie(SaisieTemps saisie) => Db.Set<SaisieTemps>().Remove(saisie);

    public void AppliquerVersionAttendue(SaisieTemps saisie, uint version) =>
        Db.Entry(saisie).Property(e => e.VersionLigne).OriginalValue = version;
}
