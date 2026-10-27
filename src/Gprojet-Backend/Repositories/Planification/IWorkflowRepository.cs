using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Repositories.Planification;

/// <summary>Repository de l'agrégat Workflow (workflow, statuts, transitions).</summary>
public interface IWorkflowRepository
{
    /// <summary>Workflow avec ses statuts et transitions (suivis par le contexte : ils servent aussi aux écritures).</summary>
    Task<Workflow?> GetDetailAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Workflow>> ListerAsync(CancellationToken ct = default);

    Task<bool> CodeExisteAsync(string code, CancellationToken ct = default);

    /// <summary>Workflow par défaut du type, s'il existe.</summary>
    Task<Workflow?> GetDefautAsync(TypeElementWorkflow type, CancellationToken ct = default);

    /// <summary>Vrai si un type de ticket, une tâche ou un ticket s'appuie sur le workflow.</summary>
    Task<bool> EstUtiliseAsync(Guid workflowId, CancellationToken ct = default);

    /// <summary>Vrai si une tâche ou un ticket porte le statut.</summary>
    Task<bool> StatutEstUtiliseAsync(Guid statutId, CancellationToken ct = default);

    Task<StatutWorkflow?> GetStatutAsync(Guid statutId, CancellationToken ct = default);

    void Ajouter(Workflow workflow);

    void Supprimer(Workflow workflow);

    void AjouterStatut(StatutWorkflow statut);

    void SupprimerStatut(StatutWorkflow statut);

    void AjouterTransition(Transition transition);

    void SupprimerTransition(Transition transition);

    void AppliquerVersionAttendue(Workflow workflow, uint version);

    void AppliquerVersionAttendue(StatutWorkflow statut, uint version);

    void AppliquerVersionAttendue(Transition transition, uint version);
}
