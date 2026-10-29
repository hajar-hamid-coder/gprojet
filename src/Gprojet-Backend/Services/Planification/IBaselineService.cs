using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Baselines (H-105) : photo immuable du planning (dates prévues et charge estimée de chaque tâche, schéma <c>planif.baseline_tache</c> ;
/// marges et criticité restent lisibles dans le planning courant, le schéma ne les fige pas). Plusieurs baselines coexistent ; aucune
/// modification après création. Rien n'est enregistré ici : l'appelant valide l'unité de travail.
/// </summary>
public interface IBaselineService
{
    /// <summary>
    /// Fige le planning du projet (le projet doit être verrouillé par l'appelant). Écriture des tâches requise (403 / 422 si clos) ;
    /// 422 si le projet n'a aucune tâche ou si une tâche n'a pas de dates prévues (planning non calculé).
    /// </summary>
    Task<Baseline> CreerAsync(Projet projet, string libelle, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Compare la baseline au planning actuel et au réel, écarts en jours ouvrés du calendrier de l'organisation (lecture en lot).</summary>
    Task<ComparaisonBaseline> ComparerAsync(Guid projetId, Baseline baseline, CancellationToken ct = default);
}
