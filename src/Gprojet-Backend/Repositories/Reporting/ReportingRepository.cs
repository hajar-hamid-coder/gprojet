using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Temps;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Reporting;

internal sealed class ReportingRepository(GpDbContext db, IHorloge horloge) : IReportingRepository
{
    // shortcut: seuil fixe (échelle 1-5 × 1-5, « critique » = zone rouge ≥ 15) ; à passer en paramètre si l'administration doit le régler.
    private const short SeuilRisqueCritique = 15;
    private const int HorizonJalonsJours = 90;
    private const string TypeVulnerabilite = "VULNERABILITE";

    public async Task<SynthesePortefeuille> SynthesePortefeuilleAsync(Perimetre perimetre, CancellationToken ct = default)
    {
        var projets = await Projets(perimetre)
            .Select(p => new { p.Statut, TypeCode = p.TypeProjet.Code, p.Priorite, p.Meteo })
            .ToListAsync(ct);
        return new SynthesePortefeuille(
            projets.Count,
            projets.CountBy(p => p.Statut).ToDictionary(),
            projets.CountBy(p => p.TypeCode).ToDictionary(),
            projets.CountBy(p => p.Priorite).ToDictionary(),
            projets.CountBy(p => p.Meteo).ToDictionary());
    }

    public async Task<IReadOnlyList<ComparatifEntite>> ComparerSousEntitesAsync(Perimetre perimetre, Guid entiteId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(perimetre);
        var entite = await db.Set<EntiteOrganisationnelle>().AsNoTracking().Where(e => e.Id == entiteId)
            .Select(e => new { e.Id, e.Libelle, e.Niveau, e.Chemin }).SingleOrDefaultAsync(ct);
        if (entite is null || !perimetre.Contient(entite.Chemin))
        {
            return [];
        }

        var enfants = await db.Set<EntiteOrganisationnelle>().AsNoTracking().Where(e => e.ParentId == entiteId && e.Actif)
            .OrderBy(e => e.Libelle).Select(e => new { e.Id, e.Libelle, e.Niveau, e.Chemin }).ToListAsync(ct);
        var projets = (await ProjetsReportingAsync(perimetre, ct)).Where(p => SousArbre(p.CheminEntite, entite.Chemin)).ToList();

        var lignes = enfants
            .Select(e => Comparatif(e.Id, e.Libelle, e.Niveau, [.. projets.Where(p => SousArbre(p.CheminEntite, e.Chemin))], perimetre.Date))
            .ToList();
        var directs = projets.Where(p => p.CheminEntite == entite.Chemin).ToList();
        if (directs.Count > 0)
        {
            lignes.Add(Comparatif(entite.Id, entite.Libelle, entite.Niveau, directs, perimetre.Date));
        }

        return lignes;
    }

    public async Task<IReadOnlyList<ProjetReporting>> ChargesEtEcartsAsync(Perimetre perimetre, CancellationToken ct = default) =>
        await ProjetsReportingAsync(perimetre, ct);

    public async Task<IReadOnlyList<ProjetReporting>> RetardsAsync(Perimetre perimetre, CancellationToken ct = default) =>
        [.. (await ProjetsReportingAsync(perimetre, ct)).Where(p => p.EstActif && (p.EstEnRetard(perimetre.Date) || p.EstEnDepassement))];

    public async Task<IReadOnlyList<AffectationEnAttente>> AffectationsEnAttenteAsync(Perimetre perimetre, CancellationToken ct = default)
    {
        var projets = Projets(perimetre).Select(p => p.Id);
        var lignes = await AffectationsRecues(perimetre)
            .Where(a => a.EstActive && a.Statut == StatutAffectation.EnAttente && projets.Contains(a.ProjetId))
            .OrderBy(a => a.DateAffectation)
            .Select(a => new { a.Id, a.ProjetId, a.Projet.Code, a.Projet.Intitule, a.EntiteCibleId, a.EntiteCible.Libelle, a.DateAffectation })
            .ToListAsync(ct);
        return [.. lignes.Select(a => new AffectationEnAttente(a.Id, a.ProjetId, a.Code, a.Intitule, a.EntiteCibleId, a.Libelle, a.DateAffectation,
            Jours(horloge.DateDe(a.DateAffectation), perimetre.Date)))];
    }

    public async Task<IReadOnlyList<DelaiAffectation>> DelaisAffectationAsync(Perimetre perimetre, CancellationToken ct = default)
    {
        // Agrégats de l'entité cible seulement : ses réponses comptent même si le projet renvoyé n'est plus visible.
        var lignes = await AffectationsRecues(perimetre)
            .Where(a => a.Statut != StatutAffectation.Annulee)
            .Select(a => new { a.EntiteCibleId, a.EntiteCible.Libelle, a.EntiteCible.Chemin, a.Statut, a.EstActive, a.DateAffectation, a.DateReponse })
            .ToListAsync(ct);
        return
        [
            .. lignes.GroupBy(a => (a.EntiteCibleId, a.Libelle, a.Chemin)).OrderBy(g => g.Key.Chemin, StringComparer.Ordinal).Select(g =>
            {
                var delais = g.Where(a => a.DateReponse is not null && a.Statut is StatutAffectation.Acceptee or StatutAffectation.Renvoyee)
                    .Select(a => Jours(horloge.DateDe(a.DateAffectation), horloge.DateDe(a.DateReponse!.Value))).ToList();
                return new DelaiAffectation(
                    g.Key.EntiteCibleId,
                    g.Key.Libelle,
                    g.Count(a => a.EstActive && a.Statut == StatutAffectation.EnAttente),
                    delais.Count,
                    delais.Count > 0 ? Math.Round((decimal)delais.Average(), 2, MidpointRounding.AwayFromZero) : null,
                    delais.Count > 0 ? delais.Max() : null);
            }),
        ];
    }

    public async Task<IReadOnlyList<ValidationEnAttente>> ValidationsEnAttenteAsync(Perimetre perimetre, CancellationToken ct = default)
    {
        var phases = db.Set<Phase>().DansPerimetre(perimetre).Where(p => p.Statut == StatutPhase.EnValidation).Select(p => p.Id);
        var lignes = await db.Set<ValidationPhase>().AsNoTracking()
            .Where(v => v.Decision == DecisionValidation.EnAttente && phases.Contains(v.PhaseId))
            .OrderBy(v => v.CreeLe).ThenBy(v => v.Id)
            .Select(v => new
            {
                v.Id, v.PhaseId, v.Phase.Nom, v.Phase.ProjetId, v.Phase.Projet.Code, v.ValideurId,
                ValideurNom = v.Valideur.Nom + " " + v.Valideur.Prenom, v.Tour, v.OrdreNiveau, v.CreeLe,
            })
            .ToListAsync(ct);
        return [.. lignes.Select(v => new ValidationEnAttente(v.Id, v.PhaseId, v.Nom, v.ProjetId, v.Code, v.ValideurId, v.ValideurNom, v.Tour, v.OrdreNiveau,
            Jours(horloge.DateDe(v.CreeLe), perimetre.Date)))];
    }

    public async Task<IReadOnlyList<JalonAEcheance>> JalonsAEcheanceAsync(Perimetre perimetre, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(perimetre);
        var jour = perimetre.Date;
        var limite = jour.AddDays(HorizonJalonsJours);
        var projets = Projets(perimetre).Select(p => p.Id);
        var lignes = await db.Set<Jalon>().AsNoTracking()
            .Where(j => projets.Contains(j.ProjetId) && j.Statut != StatutJalon.Atteint && j.Statut != StatutJalon.Annule && j.DateReelle == null
                        && j.DatePrevue >= jour && j.DatePrevue <= limite)
            .OrderBy(j => j.DatePrevue).ThenBy(j => j.Id)
            .Select(j => new { j.Id, j.ProjetId, j.Projet.Code, j.Libelle, j.DatePrevue })
            .ToListAsync(ct);
        return [.. lignes.Select(j =>
        {
            var restants = Jours(jour, j.DatePrevue);
            return new JalonAEcheance(j.Id, j.ProjetId, j.Code, j.Libelle, j.DatePrevue, restants, restants <= 30 ? 30 : restants <= 60 ? 60 : 90);
        })];
    }

    public async Task<IReadOnlyList<RisqueCritique>> RisquesCritiquesAsync(Perimetre perimetre, CancellationToken ct = default)
    {
        var projets = Projets(perimetre).Select(p => p.Id);
        return await db.Set<ElementRaid>().AsNoTracking()
            .Where(r => projets.Contains(r.ProjetId) && r.Type == TypeElementRaid.Risque
                        && (r.Statut == StatutElementRaid.Ouvert || r.Statut == StatutElementRaid.EnCours) && r.Criticite >= SeuilRisqueCritique)
            .OrderByDescending(r => r.Criticite).ThenBy(r => r.Projet.Code).ThenBy(r => r.Id)
            .Select(r => new RisqueCritique(r.Id, r.ProjetId, r.Projet.Code, r.Titre, r.Criticite!.Value, r.Statut, r.Echeance,
                r.Responsable == null ? null : r.Responsable.Nom + " " + r.Responsable.Prenom))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<VulnerabiliteCritique>> VulnerabilitesCritiquesAsync(Perimetre perimetre, CancellationToken ct = default) =>
        await db.Set<Ticket>().AsNoTracking().DansPerimetre(perimetre)
            .Where(t => t.TypeTicket.Code == TypeVulnerabilite && (t.Severite == Severite.Critique || t.Severite == Severite.Bloquante)
                        && t.Statut.Categorie != CategorieStatut.Termine)
            .OrderByDescending(t => t.Severite == Severite.Bloquante).ThenBy(t => t.CreeLe).ThenBy(t => t.Id)
            .Select(t => new VulnerabiliteCritique(t.Id, t.ProjetId, t.Projet.Code, t.Numero, t.Titre, t.Severite!.Value, t.Statut.Libelle, t.DateEcheance,
                t.Assigne == null ? null : t.Assigne.Nom + " " + t.Assigne.Prenom))
            .ToListAsync(ct);

    private IQueryable<Projet> Projets(Perimetre perimetre) => db.Set<Projet>().AsNoTracking().DansPerimetre(perimetre);

    /// <summary>Affectations dont l'entité cible est dans le périmètre (jamais celles adressées à une autre branche).</summary>
    private IQueryable<AffectationProjet> AffectationsRecues(Perimetre perimetre)
    {
        var entites = db.Set<EntiteOrganisationnelle>().DansPerimetre(perimetre).Select(e => e.Id);
        return db.Set<AffectationProjet>().AsNoTracking().Where(a => entites.Contains(a.EntiteCibleId));
    }

    private async Task<List<ProjetReporting>> ProjetsReportingAsync(Perimetre perimetre, CancellationToken ct)
    {
        var jour = perimetre.Date;
        return await Projets(perimetre).OrderBy(p => p.Code)
            .Select(p => new ProjetReporting(
                p.Id,
                p.Code,
                p.Intitule,
                p.TypeProjet.Code,
                p.Statut,
                p.Priorite,
                p.Meteo,
                p.CheminEntite,
                p.AvancementPct,
                p.DateFinPrevue,
                p.DateFinReelle,
                p.Taches.Sum(t => t.ChargeEstimeeH ?? 0m),
                db.Set<SaisieTemps>().Where(s => s.ProjetId == p.Id
                        && (s.Feuille.Statut == StatutFeuilleTemps.Validee || s.Feuille.Statut == StatutFeuilleTemps.Verrouillee))
                    .Sum(s => s.DureeH),
                p.Taches.Sum(t => t.ResteAFaireH ?? (t.ChargeEstimeeH ?? 0m) * (100m - t.AvancementPct) / 100m),
                p.Taches.Count(t => t.Statut.Categorie != CategorieStatut.Termine && t.DateFinPrevue < jour)))
            .ToListAsync(ct);
    }

    private static ComparatifEntite Comparatif(Guid id, string libelle, NiveauEntite niveau, List<ProjetReporting> projets, DateOnly jour) =>
        new(id, libelle, niveau, projets.Count, projets.Count(p => p.EstEnRetard(jour)),
            projets.Count > 0 ? Math.Round(projets.Average(p => p.AvancementPct), 2, MidpointRounding.AwayFromZero) : 0m,
            projets.Sum(p => p.EstimeH), projets.Sum(p => p.ConsommeH), projets.Sum(p => p.ResteH));

    private static bool SousArbre(string chemin, string racine) => chemin == racine || chemin.StartsWith(racine + '.', StringComparison.Ordinal);

    private static int Jours(DateOnly depuis, DateOnly jusqua) => jusqua.DayNumber - depuis.DayNumber;
}
