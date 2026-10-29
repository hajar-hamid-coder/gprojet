using System.Globalization;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Temps;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Temps;

internal sealed class ChargeTempsRepository(GpDbContext db) : RepositoryBase<AlerteCharge>(db), IChargeTempsRepository
{
    public async Task<ChargeProjet?> ObtenirChargeAsync(Guid projetId, CancellationToken ct = default)
    {
        var projet = await Db.Set<Projet>().AsNoTracking().Where(p => p.Id == projetId)
            .Select(p => new { p.Id, p.Code, p.Intitule, p.DateDebutReelle, p.DateDebutPrevue }).FirstOrDefaultAsync(ct);
        if (projet is null)
        {
            return null;
        }

        // Une seule lecture des heures validées du projet, ventilées par tâche (clé null : saisies sans tâche).
        var parTache = await Db.Set<SaisieTemps>().AsNoTracking()
            .Where(s => s.ProjetId == projetId && (s.Feuille.Statut == StatutFeuilleTemps.Validee || s.Feuille.Statut == StatutFeuilleTemps.Verrouillee))
            .GroupBy(s => s.TacheId).Select(g => new { TacheId = g.Key, Heures = g.Sum(s => s.DureeH) }).ToListAsync(ct);
        var consomme = parTache.ToDictionary(x => x.TacheId ?? Guid.Empty, x => x.Heures);

        var phases = await Db.Set<Phase>().AsNoTracking().Where(p => p.ProjetId == projetId).OrderBy(p => p.Ordre)
            .Select(p => new { p.Id, p.Nom }).ToListAsync(ct);
        var taches = await Db.Set<Tache>().AsNoTracking().Where(t => t.ProjetId == projetId).OrderBy(t => t.CodeWbs)
            .Select(t => new { t.Id, t.PhaseId, t.CodeWbs, t.Titre, t.ChargeEstimeeH, t.ResteAFaireH, t.AvancementPct }).ToListAsync(ct);

        return new ChargeProjet(
            projet.Id,
            $"{projet.Code} {projet.Intitule}",
            projet.DateDebutReelle ?? projet.DateDebutPrevue,
            consomme.Values.Sum(),
            [.. phases.Select(p => new ChargeElement(p.Id, null, p.Nom, null, null, 0m, 0m))],
            [.. taches.Select(t => new ChargeElement(t.Id, t.PhaseId, $"{t.CodeWbs} {t.Titre}", t.ChargeEstimeeH, t.ResteAFaireH, t.AvancementPct, consomme.GetValueOrDefault(t.Id)))]);
    }

    public async Task<decimal> ObtenirSeuilChargeConsommeePctAsync(CancellationToken ct = default)
    {
        var valeur = await Db.Set<Parametre>().AsNoTracking().Where(p => p.Cle == "alerte.seuil_charge_consommee_pct").Select(p => p.Valeur).FirstOrDefaultAsync(ct);
        return decimal.TryParse(valeur, NumberStyles.Number, CultureInfo.InvariantCulture, out var seuil) && seuil > 0 ? seuil : 80m;
    }

    public async Task<IReadOnlyList<ProjetEnCours>> ListerProjetsEnCoursAsync(CancellationToken ct = default) =>
        await Db.Set<Projet>().AsNoTracking().Where(p => p.Statut == StatutProjet.EnCours).OrderBy(p => p.Code)
            .Select(p => new ProjetEnCours(p.Id, p.Code, p.ChefProjetId, (p.EntitePorteuse ?? p.EntiteCreatrice).ResponsableId))
            .ToListAsync(ct);

    public Task<List<AlerteCharge>> ListerAlertesAsync(Guid projetId, CancellationToken ct = default) =>
        Db.Set<AlerteCharge>().Where(a => a.ProjetId == projetId).ToListAsync(ct);

    public void AjouterAlerte(AlerteCharge alerte) => Ajouter(alerte);

    public void SupprimerAlerte(AlerteCharge alerte) => Supprimer(alerte);
}
