using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Temps;

namespace Gprojet.Backend.Services.Temps;

/// <summary>
/// Chronomètre de l'agent (pas de commit : le cas d'usage le gère). Démarrer ou arrêter prend le verrou de l'agent, puis celui de la
/// feuille. Un arrêt refusé (feuille non modifiable, plafond de 24 h, ticket sorti du périmètre) laisse le chronomètre actif.
/// </summary>
public interface IChronometreService
{
    Task<Chronometre?> ObtenirActifAsync(Guid agentId, CancellationToken ct = default);

    /// <summary>
    /// Démarre depuis un ticket (tâche et projet déduits ; catégorie fournie ou « DEVELOPPEMENT »). Un chronomètre déjà actif est d'abord
    /// converti en saisie ; si cette saisie est refusée, rien n'est démarré.
    /// </summary>
    Task<Chronometre> DemarrerAsync(Guid agentId, Guid ticketId, Guid? categorieId, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Arrête le chronomètre actif et renvoie la saisie CHRONO créée sur le jour de début ; introuvable s'il n'y en a pas.</summary>
    Task<SaisieTemps> ArreterAsync(Guid agentId, Perimetre perimetre, CancellationToken ct = default);
}
