using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Planification;

public sealed class BaselineService(
    IBaselineRepository baselines,
    ITacheRepository taches,
    IPhaseRepository phases,
    ICalendrierRepository calendrier,
    ISuiviProjetService suivi,
    IHorloge horloge) : IBaselineService
{
    public async Task<Baseline> CreerAsync(Projet projet, string libelle, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        var liste = await taches.ListerAsync(projet.Id, ct);
        if (liste.Count == 0)
        {
            throw new RegleMetierException("Le projet n'a aucune tâche à figer.");
        }

        if (liste.Any(t => t.DateDebutPrevue is null || t.DateFinPrevue is null))
        {
            throw new RegleMetierException("Calculez le planning (date de début prévue du projet, puis recalcul) avant de figer une baseline.");
        }

        var baseline = new Baseline { ProjetId = projet.Id, Libelle = libelle.Trim(), DateCreation = horloge.Maintenant };
        foreach (var t in liste)
        {
            baseline.BaselineTaches.Add(new BaselineTache { TacheId = t.Id, DateDebut = t.DateDebutPrevue, DateFin = t.DateFinPrevue, ChargeH = t.ChargeEstimeeH });
        }

        baselines.Ajouter(baseline);
        return baseline;
    }

    public async Task<ComparaisonBaseline> ComparerAsync(Guid projetId, Baseline baseline, CancellationToken ct = default)
    {
        var lignes = await baselines.ListerLignesAsync(baseline.Id, ct);
        var courantes = await taches.ListerAsync(projetId, ct);
        var phasesActuelles = await phases.ListerAsync(projetId, ct);

        var dates = lignes.SelectMany(l => new[] { l.DateDebut, l.DateFin })
            .Concat(courantes.SelectMany(t => new[] { t.DateDebutPrevue, t.DateFinPrevue, t.DateDebutReelle, t.DateFinReelle }))
            .OfType<DateOnly>().ToList();
        if (dates.Count == 0)
        {
            return ComparateurBaseline.Comparer(lignes, courantes, phasesActuelles, (_, _) => 0);
        }

        var (debut, fin) = (dates.Min(), dates.Max());
        var feries = (await calendrier.ListerAsync(debut, fin, ct)).Select(j => j.DateFerie).ToHashSet();
        var ouvre = new CalendrierOuvre(debut, await calendrier.ObtenirJoursSemaineOuvresAsync(ct), feries);
        return ComparateurBaseline.Comparer(lignes, courantes, phasesActuelles, (de, vers) => ouvre.Index(vers) - ouvre.Index(de));
    }
}
