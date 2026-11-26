using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Services.Securite;

/// <summary>
/// Checklists de sécurité (OWASP Top 10, ASVS) d'un projet ou d'une phase. Écriture : droit d'écriture du projet (403, 422 si clos).
/// Une checklist est TERMINEE quand plus aucun point n'est A_VERIFIER. Garde-fou de phase : si le paramètre <c>securite.checklist_obligatoire_phase</c> est vrai,
/// la phase doit avoir au moins une checklist et toutes doivent être terminées, sinon 409.
/// </summary>
public interface IChecklistSecuriteService
{
    Task<ChecklistSecurite> CreerAsync(Projet projet, Phase? phase, ReferentielSecurite referentiel, string? titre, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task DeciderPointAsync(Projet projet, ChecklistSecurite checklist, Guid pointId, StatutPointControle statut, string? commentaire, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>Lève <see cref="Gprojet.Backend.Common.ConflitException"/> si le paramètre l'exige et que les checklists de la phase sont absentes ou incomplètes.</summary>
    Task ExigerCompletesAsync(Phase phase, CancellationToken ct = default);
}
