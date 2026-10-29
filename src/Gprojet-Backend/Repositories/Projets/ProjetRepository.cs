using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;

namespace Gprojet.Backend.Repositories.Projets;

internal sealed class ProjetRepository(GpDbContext db) : RepositoryBase<Projet>(db), IProjetRepository
{
    public Task<Projet?> ObtenirAsync(Guid id, Perimetre perimetre, CancellationToken ct = default) =>
        Db.Set<Projet>().AsNoTracking().DansPerimetre(perimetre)
            .Include(p => p.Phases.OrderBy(ph => ph.Ordre))
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<PageResultat<Projet>> RechercherAsync(Perimetre perimetre, StatutProjet? statut, Guid? typeProjetId, Priorite? priorite, Meteo? meteo, Guid? entiteId, PageRequete page, CancellationToken ct = default)
    {
        var requete = Db.Set<Projet>().AsNoTracking().DansPerimetre(perimetre)
            .Where(p => (statut == null || p.Statut == statut) && (typeProjetId == null || p.TypeProjetId == typeProjetId)
                && (priorite == null || p.Priorite == priorite) && (meteo == null || p.Meteo == meteo));
        if (entiteId is { } id)
        {
            var racine = await Db.Set<EntiteOrganisationnelle>().Where(e => e.Id == id).Select(e => e.Chemin).FirstOrDefaultAsync(ct);
            if (racine is null)
            {
                return new PageResultat<Projet>([], 0, page.Page, page.Taille);
            }

            requete = requete.Where(p => ((LTree)p.CheminEntite).IsDescendantOf(new LTree(racine)));
        }

        var total = await requete.CountAsync(ct);
        var elements = await requete.OrderBy(p => p.Code).ThenBy(p => p.Id).Skip(page.Decalage).Take(page.Taille).ToListAsync(ct);
        return new PageResultat<Projet>(elements, total, page.Page, page.Taille);
    }

    public async Task<IReadOnlyList<Projet>> ListerAAccepterAsync(Perimetre perimetre, IReadOnlyCollection<Guid> entites, CancellationToken ct = default) =>
        await Db.Set<Projet>().AsNoTracking().DansPerimetre(perimetre)
            .Where(p => p.AffectationProjets.Any(a => a.EstActive && a.Statut == StatutAffectation.EnAttente && entites.Contains(a.EntiteCibleId)))
            .Include(p => p.AffectationProjets.Where(a => a.EstActive && a.Statut == StatutAffectation.EnAttente)).ThenInclude(a => a.EntiteSource)
            .Include(p => p.AffectationProjets.Where(a => a.EstActive && a.Statut == StatutAffectation.EnAttente)).ThenInclude(a => a.EntiteCible)
            .OrderBy(p => p.Code).ThenBy(p => p.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Projet>> ListerAAffecterAsync(Perimetre perimetre, IReadOnlyCollection<Guid> entites, CancellationToken ct = default) =>
        await Db.Set<Projet>().AsNoTracking().DansPerimetre(perimetre)
            .Where(p => p.Statut == StatutProjet.EnAffectation
                && entites.Contains(p.EntitePorteuseId ?? p.EntiteCreatriceId)
                && !p.AffectationProjets.Any(a => a.Statut == StatutAffectation.EnAttente))
            .OrderBy(p => p.Code).ThenBy(p => p.Id)
            .ToListAsync(ct);

    public async Task<string> ObtenirPrefixeCodeAsync(CancellationToken ct = default)
    {
        var valeur = await Db.Set<Parametre>().AsNoTracking().Where(p => p.Cle == "projet.prefixe_code").Select(p => p.Valeur).FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(valeur) ? "PRJ" : valeur.Trim();
    }

    public async Task<int> ObtenirDelaiAffectationJoursAsync(CancellationToken ct = default)
    {
        var valeur = await Db.Set<Parametre>().AsNoTracking().Where(p => p.Cle == "alerte.delai_affectation_jours").Select(p => p.Valeur).FirstOrDefaultAsync(ct);
        return int.TryParse(valeur, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var jours) && jours >= 0 ? jours : 5;
    }

    // Requête système volontairement hors DansPerimetre : le job n'agit pour aucun utilisateur.
    public async Task<IReadOnlyList<AffectationProjet>> ListerEnAttenteAvantAsync(DateTimeOffset avant, CancellationToken ct = default) =>
        await Db.Set<AffectationProjet>().AsNoTracking().Include(a => a.EntiteCible)
            .Where(a => a.EstActive && a.Statut == StatutAffectation.EnAttente && a.DateAffectation < avant && !a.Projet.EstSupprime)
            .OrderBy(a => a.DateAffectation).ThenBy(a => a.Id)
            .ToListAsync(ct);

    public Task<Projet?> VerrouillerPourAffectationAsync(Guid id, Perimetre perimetre, CancellationToken ct = default) =>
        VerrouillerAsync(id, perimetre, q => q.Include(p => p.AffectationProjets), ct);

    public Task EcrireAvancementAsync(Guid id, decimal chargeEstimeeJh, decimal avancementPct, CancellationToken ct = default) =>
        Db.Set<Projet>().Where(p => p.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(p => p.ChargeEstimeeJh, chargeEstimeeJh).SetProperty(p => p.AvancementPct, avancementPct), ct);

    public Task<Projet?> VerrouillerPourEquipeAsync(Guid id, Perimetre perimetre, CancellationToken ct = default) =>
        VerrouillerAsync(id, perimetre, q => q.Include(p => p.MembreProjets), ct);

    public Task<Projet?> VerrouillerPourSuiviAsync(Guid id, Perimetre perimetre, CancellationToken ct = default) =>
        VerrouillerAsync(id, perimetre, q => q.Include(p => p.MembreProjets).Include(p => p.EntitePorteuse).Include(p => p.EntiteCreatrice), ct);

    private async Task<Projet?> VerrouillerAsync(Guid id, Perimetre perimetre, Func<IQueryable<Projet>, IQueryable<Projet>> charger, CancellationToken ct)
    {
        if (Db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Le verrou du projet n'a de sens que dans la transaction du cas d'usage (IUnitOfWork.ExecuterDansTransactionAsync).");
        }

        await Db.Database.ExecuteSqlAsync($"SELECT 1 FROM projet.projet WHERE id = {id} FOR UPDATE", ct);
        return await charger(Db.Set<Projet>().DansPerimetre(perimetre))
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public Task<bool> EstVisibleAsync(Guid id, Perimetre perimetre, CancellationToken ct = default) =>
        Db.Set<Projet>().DansPerimetre(perimetre).AnyAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<AffectationProjet>> ListerAffectationsAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<AffectationProjet>().AsNoTracking()
            .Include(a => a.EntiteSource)
            .Include(a => a.EntiteCible)
            .Include(a => a.AffectePar)
            .Include(a => a.ReponduPar)
            .Where(a => a.ProjetId == projetId)
            .OrderBy(a => a.DateAffectation).ThenBy(a => a.Id)
            .ToListAsync(ct);

    public void AjouterAffectation(AffectationProjet affectation) => Db.Set<AffectationProjet>().Add(affectation);

    public async Task<IReadOnlyList<MembreProjet>> ListerMembresAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<MembreProjet>().AsNoTracking().Include(m => m.Agent)
            .Where(m => m.ProjetId == projetId)
            .OrderBy(m => m.RoleProjet).ThenBy(m => m.CreeLe).ThenBy(m => m.Id)
            .ToListAsync(ct);

    public void AjouterMembre(MembreProjet membre) => Db.Set<MembreProjet>().Add(membre);

    public void SupprimerMembre(MembreProjet membre) => Db.Set<MembreProjet>().Remove(membre);

    public async Task<decimal> SommeQuotasAutresMembresAsync(Guid agentId, Guid sauf, DateOnly? debut, DateOnly? fin, CancellationToken ct = default) =>
        await Db.Set<MembreProjet>().AsNoTracking()
            .Where(m => m.AgentId == agentId && m.Id != sauf
                && m.RoleProjet != RoleProjet.Observateur
                && m.Projet.Statut != StatutProjet.Cloture && m.Projet.Statut != StatutProjet.Archive
                && (fin == null || m.DateDebut == null || m.DateDebut <= fin)
                && (debut == null || m.DateFin == null || m.DateFin >= debut))
            .SumAsync(m => m.QuotaPct, ct);

    public Task<Projet?> ObtenirPourSuiviAsync(Guid id, Perimetre perimetre, CancellationToken ct = default) =>
        Db.Set<Projet>().DansPerimetre(perimetre)
            .Include(p => p.MembreProjets)
            .Include(p => p.EntitePorteuse)
            .Include(p => p.EntiteCreatrice)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> PhaseDuProjetAsync(Guid projetId, Guid phaseId, CancellationToken ct = default) =>
        Db.Set<Phase>().AnyAsync(ph => ph.Id == phaseId && ph.ProjetId == projetId, ct);

    public async Task<IReadOnlyList<Jalon>> ListerJalonsAsync(Guid projetId, CancellationToken ct = default) =>
        await Db.Set<Jalon>().AsNoTracking().Where(j => j.ProjetId == projetId)
            .OrderBy(j => j.DatePrevue).ThenBy(j => j.Id).ToListAsync(ct);

    public Task<Jalon?> ObtenirJalonAsync(Guid projetId, Guid jalonId, CancellationToken ct = default) =>
        Db.Set<Jalon>().FirstOrDefaultAsync(j => j.Id == jalonId && j.ProjetId == projetId, ct);

    public void AjouterJalon(Jalon jalon) => Db.Set<Jalon>().Add(jalon);

    public void SupprimerJalon(Jalon jalon) => Db.Set<Jalon>().Remove(jalon);

    public async Task<IReadOnlyList<ElementRaid>> ListerRaidAsync(Guid projetId, TypeElementRaid? type, StatutElementRaid? statut, CancellationToken ct = default) =>
        await Db.Set<ElementRaid>().AsNoTracking().Include(e => e.Responsable)
            .Where(e => e.ProjetId == projetId && (type == null || e.Type == type) && (statut == null || e.Statut == statut))
            .OrderByDescending(e => e.Criticite ?? 0).ThenBy(e => e.CreeLe).ThenBy(e => e.Id)
            .ToListAsync(ct);

    public Task<ElementRaid?> ObtenirRaidAsync(Guid projetId, Guid elementId, CancellationToken ct = default) =>
        Db.Set<ElementRaid>().FirstOrDefaultAsync(e => e.Id == elementId && e.ProjetId == projetId, ct);

    public void AjouterRaid(ElementRaid element) => Db.Set<ElementRaid>().Add(element);

    public void SupprimerRaid(ElementRaid element) => Db.Set<ElementRaid>().Remove(element);
}
