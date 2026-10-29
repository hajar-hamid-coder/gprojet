using Gprojet.Backend.Common;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Temps;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Services.Temps;

/// <summary>
/// Synthèse de charge (H-120) : consommé = saisies des feuilles VALIDEE et VERROUILLEE ; estimé et reste = tâches (phase et projet = somme
/// de leurs tâches ; le reste d'une tâche jamais recalculée vaut estimé × (1 − avancement)). Formules : <see cref="CalculCharge"/> ;
/// reprévision de la date de fin : <see cref="Reprevision"/>.
/// </summary>
public sealed class SyntheseChargeService(IChargeTempsRepository charges, ICalendrierRepository calendrier) : ISyntheseChargeService
{
    // shortcut: fériés lus sur 10 ans à partir d'aujourd'hui, au-delà ils sont ignorés ; à revoir si la vélocité donne des fins lointaines.
    private const int AnneesDeFeries = 10;

    public async Task<SyntheseCalculee?> CalculerAsync(Guid projetId, DateOnly aujourdhui, CancellationToken ct = default)
    {
        var charge = await charges.ObtenirChargeAsync(projetId, ct);
        if (charge is null)
        {
            return null;
        }

        var heuresParJour = await calendrier.ObtenirHeuresParJourAsync(ct);
        var seuil = await charges.ObtenirSeuilChargeConsommeePctAsync(ct);
        var taches = charge.Taches.Select(t => (T: t, Estime: t.EstimeH ?? 0m, Reste: t.ResteH ?? (t.EstimeH ?? 0m) * (100m - t.AvancementPct) / 100m)).ToList();

        var lignesTaches = taches.Select(x => CalculCharge.Ligne(x.T.Id, x.T.ParentId, x.T.Libelle, x.Estime, x.T.ConsommeH, x.Reste, heuresParJour, seuil)).ToList();
        var lignesPhases = charge.Phases.Select(p =>
        {
            var siennes = taches.Where(x => x.T.ParentId == p.Id).ToList();
            return CalculCharge.Ligne(p.Id, null, p.Libelle, siennes.Sum(x => x.Estime), siennes.Sum(x => x.T.ConsommeH), siennes.Sum(x => x.Reste), heuresParJour, seuil);
        }).ToList();
        var estimeH = taches.Sum(x => x.Estime);
        var resteH = taches.Sum(x => x.Reste);
        var projet = CalculCharge.Ligne(charge.Id, null, charge.Libelle, estimeH, charge.ConsommeH, resteH, heuresParJour, seuil);

        return new SyntheseCalculee(projet, lignesPhases, lignesTaches, await FinReprevueAsync(charge.DateDebut, aujourdhui, estimeH / heuresParJour, resteH / heuresParJour, ct), seuil);
    }

    private async Task<DateOnly?> FinReprevueAsync(DateOnly? debut, DateOnly aujourdhui, decimal estimeJ, decimal resteJ, CancellationToken ct)
    {
        if (debut is null || debut >= aujourdhui)
        {
            return null;
        }

        var feries = (await calendrier.ListerAsync(debut.Value, aujourdhui.AddYears(AnneesDeFeries), ct)).Select(j => j.DateFerie).ToHashSet();
        return Reprevision.FinReprevue(debut, aujourdhui, estimeJ, resteJ, new CalendrierOuvre(debut.Value, await calendrier.ObtenirJoursSemaineOuvresAsync(ct), feries));
    }
}
