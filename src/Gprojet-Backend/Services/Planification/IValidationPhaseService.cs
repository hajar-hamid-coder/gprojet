using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Démarrage d'une phase et validation de fin de phase (gate, H-093). Le projet doit avoir été chargé sous verrou avec son équipe
/// et ses entités (<c>VerrouillerPourSuiviAsync</c>) ; aucun enregistrement ici.
/// Circuit : niveau 1 = chef de l'entité détentrice du projet ; niveau 2 = chef de l'entité parente si le paramètre
/// <c>phase.validation_chef_division</c> est vrai et que la détentrice est un service. Décide d'un niveau quiconque a le droit
/// <c>Valider</c> sur l'entité du niveau (son chef, un chef au-dessus, un délégataire <c>peut_valider</c>), sauf le soumetteur du tour.
/// Une soumission = un tour (1, 2, …) dont les lignes ne sont jamais réécrites ; un rejet est motivé et remet la phase EN_COURS.
/// </summary>
public interface IValidationPhaseService
{
    /// <summary>
    /// A_VENIR → EN_COURS selon le mode d'enchaînement de la phase vis-à-vis de la précédente (ordre - 1) :
    /// SEQUENTIEL = précédente VALIDEE ; CHEVAUCHEMENT p % = précédente VALIDEE ou avancement_pct ≥ p ; PARALLELE = toujours.
    /// </summary>
    Task DemarrerAsync(Projet projet, Phase phase, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>EN_COURS → EN_VALIDATION ; ouvre le niveau 1 du tour suivant et le renvoie.</summary>
    Task<ValidationPhase> SoumettreAsync(Projet projet, Phase phase, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Décide du niveau en attente du tour courant ; le dernier niveau approuvé rend la phase VALIDEE.</summary>
    Task<ResultatDecisionPhase> DeciderAsync(Projet projet, Phase phase, bool approuver, string? commentaire, Guid acteurId,
        DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default);
}
