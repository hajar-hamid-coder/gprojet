namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Un niveau d'un tour de validation de fin de phase. Chaque soumission ouvre un tour (1, 2, …) ; les tours précédents
/// restent consultables. <see cref="ValideurId"/> = chef de l'entité du niveau au moment de la demande.
/// </summary>
public sealed record ValidationPhaseDto(
    Guid Id,
    Guid PhaseId,
    short Tour,
    short OrdreNiveau,
    Guid ValideurId,
    DecisionDeValidation Decision,
    string? Commentaire,
    DateTimeOffset DemandeeLe,
    DateTimeOffset? DateDecision);
