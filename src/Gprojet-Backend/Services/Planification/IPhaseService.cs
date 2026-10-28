using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Phases d'un projet et leurs livrables (H-091). Le projet doit avoir été chargé avec son équipe (<c>ObtenirPourSuiviAsync</c>) ;
/// aucun enregistrement ici. Écriture réservée à ceux qui modifient le suivi du projet (403), projet clos ou archivé : 422.
/// Les ordres d'un projet restent 1..n contigus après chaque création, déplacement ou suppression.
/// </summary>
public interface IPhaseService
{
    /// <summary>Crée la phase à la position <paramref name="ordre"/> (fin de liste si absent ou trop grand).</summary>
    Task CreerAsync(Projet projet, Phase saisie, short? ordre, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Applique les champs saisis (hors ordre et statut) à <paramref name="existante"/>.</summary>
    Task ModifierAsync(Projet projet, Phase existante, Phase saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task DeplacerAsync(Projet projet, Phase phase, short ordre, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Suppression logique, refusée (409) si la phase contient des tâches ; renumérote les phases restantes.</summary>
    Task SupprimerAsync(Projet projet, Phase phase, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task AjouterLivrableAsync(Projet projet, Phase phase, Livrable saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task ModifierLivrableAsync(Projet projet, Livrable existant, Livrable saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerLivrableAsync(Projet projet, Livrable livrable, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
