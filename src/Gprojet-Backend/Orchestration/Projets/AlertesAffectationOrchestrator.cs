using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Projets.Evenements;

namespace Gprojet.Backend.Orchestration.Projets;

/// <summary>
/// Cas d'usage du job quotidien (H-087) : une <see cref="AlerteNonAffectation"/> par affectation en attente depuis plus de
/// <c>alerte.delai_affectation_jours</c> jours (jour civil de dépôt, fuseau métier, strictement avant aujourd'hui moins le délai).
/// Lecture seule, sans transaction ; tourne hors requête, donc hors périmètre utilisateur.
/// </summary>
public sealed class AlertesAffectationOrchestrator(IProjetRepository projets, IHorloge horloge, IPublicateurEvenements evenements)
{
    /// <summary>Publie les alertes et renvoie leur nombre.</summary>
    public async Task<int> AlerterAsync(CancellationToken ct = default)
    {
        var delai = await projets.ObtenirDelaiAffectationJoursAsync(ct);
        var aujourdhui = horloge.Aujourdhui;
        // Borne large côté base (tout jour civil éligible est avant maintenant - délai) ; le filtre exact se fait par jour civil.
        var candidates = await projets.ListerEnAttenteAvantAsync(horloge.Maintenant.AddDays(-delai), ct);
        var alertes = 0;
        foreach (var a in candidates)
        {
            var ecoules = aujourdhui.DayNumber - horloge.DateDe(a.DateAffectation).DayNumber;
            if (ecoules <= delai)
            {
                continue;
            }

            await evenements.PublierAsync(new AlerteNonAffectation(a.ProjetId, a.Id, a.EntiteCibleId, a.EntiteCible.ResponsableId, ecoules), ct);
            alertes++;
        }

        return alertes;
    }
}
