using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Repositories.Securite;

/// <summary>Checklists de sécurité (avec leurs points). L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IChecklistSecuriteRepository
{
    Task<IReadOnlyList<ChecklistSecurite>> ListerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Checklists d'une phase, sans suivi.</summary>
    Task<IReadOnlyList<ChecklistSecurite>> ListerDePhaseAsync(Guid phaseId, CancellationToken ct = default);

    /// <summary>Checklist suivie par le contexte, ou null si elle n'appartient pas au projet.</summary>
    Task<ChecklistSecurite?> ObtenirAsync(Guid projetId, Guid checklistId, CancellationToken ct = default);

    /// <summary>Paramètre <c>securite.checklist_obligatoire_phase</c> (absent = faux).</summary>
    Task<bool> ObligatoireAsync(CancellationToken ct = default);

    void Ajouter(ChecklistSecurite checklist);
}
