namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>
/// PV de recette (VABF, VSR…) généré depuis une campagne : en-tête, cas passés / échoués (échec ou bloqué) / non exécutés / non applicables avec leur dernier résultat,
/// réserves et couverture des exigences du projet à la date de génération. Brouillon jusqu'à la validation métier, puis <see cref="Statut"/> = Valide (ValideParId, ValideLe).
/// </summary>
public sealed record PvRecetteDto(
    Guid CampagneId,
    string CodeCampagne,
    string TitreCampagne,
    TypeDeCampagne Type,
    string Version,
    Guid ProjetId,
    string CodeProjet,
    string IntituleProjet,
    string CodePlan,
    string TitrePlan,
    string? Environnement,
    DateTimeOffset? DebutLe,
    DateTimeOffset? FinLe,
    DateTimeOffset GenereLe,
    StatutDePv Statut,
    Guid? ValideParId,
    DateTimeOffset? ValideLe,
    string? Reserves,
    IReadOnlyList<LignePvDto> Passes,
    IReadOnlyList<LignePvDto> Echoues,
    IReadOnlyList<LignePvDto> NonExecutes,
    IReadOnlyList<LignePvDto> NonApplicables,
    CouvertureExigencesDto Couverture);
