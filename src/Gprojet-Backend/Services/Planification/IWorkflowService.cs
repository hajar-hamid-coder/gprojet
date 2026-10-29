using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Services.Planification;

/// <summary>Règles des workflows (pas de commit : le cas d'usage le gère).</summary>
public interface IWorkflowService
{
    /// <summary>Raisons d'invalidité : un seul statut initial et au moins un statut TERMINE. Vide = valide.</summary>
    IReadOnlyList<string> Anomalies(Workflow workflow);

    /// <summary>Code unique (409).</summary>
    Task<Workflow> CreerAsync(string code, string libelle, TypeElementWorkflow type, CancellationToken ct = default);

    /// <summary>Libellé ; le défaut exige un workflow valide (422) et unique par type (409).</summary>
    Task ModifierAsync(Workflow workflow, string libelle, bool estDefaut, CancellationToken ct = default);

    /// <summary>409 si utilisé ou par défaut ; supprime aussi statuts et transitions.</summary>
    Task SupprimerAsync(Workflow workflow, CancellationToken ct = default);

    /// <summary>Code unique dans le workflow (409), un seul statut initial (409).</summary>
    StatutWorkflow AjouterStatut(Workflow workflow, StatutWorkflow statut);

    /// <summary>Ne doit pas rendre invalide un workflow valide (422) ; un seul statut initial (409).</summary>
    void ModifierStatut(Workflow workflow, StatutWorkflow statut, string libelle, CategorieStatut categorie, string? couleur, short ordre, bool estInitial);

    /// <summary>409 si une tâche ou un ticket porte le statut ; 422 si le workflow valide devient invalide ; retire ses transitions.</summary>
    Task SupprimerStatutAsync(Workflow workflow, StatutWorkflow statut, CancellationToken ct = default);

    /// <summary>Statuts du workflow, distincts (400), paire inédite (409).</summary>
    Transition AjouterTransition(Workflow workflow, Guid depuisId, Guid versId, string? libelle, IReadOnlyList<string> roles);

    void SupprimerTransition(Transition transition);

    /// <summary>Transitions des workflows du type que l'agent peut effectuer dans le projet (rôle de projet actif ; liste de rôles vide = tous).</summary>
    Task<IReadOnlyList<Transition>> ListerTransitionsAutoriseesAsync(Guid projetId, Guid agentId, TypeElementWorkflow type, CancellationToken ct = default);

    /// <summary>
    /// La transition de l'élément (statut actuel du projet) vers <paramref name="statutVersId"/> est-elle permise à l'agent ?
    /// Workflow valide, transition déclarée, puis rôle de projet de l'agent dans les rôles autorisés (liste vide = tous).
    /// </summary>
    Task<DecisionTransition> PeutTransiterAsync(Guid projetId, Guid statutActuelId, Guid statutVersId, Guid agentId, CancellationToken ct = default);
}
