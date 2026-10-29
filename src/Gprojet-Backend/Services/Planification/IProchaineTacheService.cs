using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// « Ma prochaine tâche » (H-108). Parmi des tâches candidates (A_FAIRE, de l'utilisateur), retient les tâches prêtes : tous les prédécesseurs
/// satisfaits au démarrage (FD : terminé ; DD : démarré ; FF et DF sans effet), puis la plus prioritaire (Critique, Haute, Normale, Basse),
/// à égalité la date de début prévue la plus proche (sans date en dernier), puis le projet et le code WBS. Aucune tâche prête : null.
/// </summary>
public interface IProchaineTacheService
{
    Task<Tache?> ChoisirAsync(IReadOnlyList<Tache> candidates, CancellationToken ct = default);
}
