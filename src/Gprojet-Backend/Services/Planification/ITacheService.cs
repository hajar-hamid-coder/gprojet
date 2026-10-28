using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Tâches d'un projet (H-095). Le projet doit avoir été chargé avec son équipe ; aucun enregistrement ici. Écriture : mêmes droits que
/// les phases (403, 422 si projet clos). Les ordres d'une phase restent 1..n et le code WBS « phase.tâche » est recalculé à chaque écriture.
/// </summary>
public interface ITacheService
{
    /// <summary>Charge estimée PERT (O + 4M + P) / 6, arrondie à 0,01 h.</summary>
    decimal CalculerPert(decimal optimiste, decimal probable, decimal pessimiste);

    /// <summary>Crée la tâche dans <paramref name="phase"/> à la position <paramref name="ordre"/> (fin de liste si absent), au statut initial.</summary>
    Task CreerAsync(Projet projet, Phase phase, Tache saisie, decimal? probableH, short? ordre, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Applique les champs saisis (hors phase, ordre, statut) à <paramref name="existante"/>.</summary>
    Task ModifierAsync(Projet projet, Tache existante, Tache saisie, decimal? probableH, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Déplace la tâche à la position <paramref name="ordre"/> de <paramref name="phaseCible"/> (éventuellement une autre phase).</summary>
    Task DeplacerAsync(Projet projet, Tache tache, Phase phaseCible, short ordre, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Suppression logique, refusée (409) si la tâche a des tickets, du temps saisi ou des dépendances.</summary>
    Task SupprimerAsync(Projet projet, Tache tache, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
