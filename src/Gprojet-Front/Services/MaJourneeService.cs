using Gprojet.Front.Api;
using Gprojet.Front.Models.Planification;

namespace Gprojet.Front.Services;

/// <summary>
/// Logique de « Ma journée » : ne filtre que les données déjà limitées à l'agent connecté (api/moi/*) et sa feuille de temps.
/// Les erreurs d'API (<see cref="ApiException"/>) remontent à la page, sauf la lecture de temps, qui n'est qu'un rappel.
/// </summary>
public sealed class MaJourneeService(PlanificationService planification, TempsApiClient temps, TimeProvider horloge)
{
    public async Task<JourneeDuJour> ChargerAsync(CancellationToken ct = default)
    {
        var jour = DateOnly.FromDateTime(horloge.GetLocalNow().DateTime);
        var travail = await planification.ChargerMonTravailAsync(ct);
        var etatTemps = await EtatTempsAsync(jour, ct);
        return new JourneeDuJour(
            jour,
            [.. travail.Tickets.Where(k => k.DateEcheance == jour)],
            travail.Prochaine is { } p && p.Tache.DateFinPrevue == jour ? p : null,
            etatTemps,
            travail.Statuts);
    }

    // shortcut: jour ouvré = lundi à vendredi ; les jours fériés ne sont pas pris en compte.
    private async Task<EtatTempsJour> EtatTempsAsync(DateOnly jour, CancellationToken ct)
    {
        if (jour.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return EtatTempsJour.NonConcerne;
        }

        var lundi = jour.AddDays(1 - (int)jour.DayOfWeek);
        try
        {
            var feuille = await temps.ObtenirFeuilleAsync(lundi, ct);
            return feuille?.Saisies.Any(s => s.DateSaisie == jour) == true ? EtatTempsJour.Saisi : EtatTempsJour.ASaisir;
        }
        catch (Exception e) when (e is ApiException or HttpRequestException)
        {
            // Le rappel de saisie est un confort : une lecture en échec ne bloque pas la page.
            return EtatTempsJour.NonConcerne;
        }
    }
}
