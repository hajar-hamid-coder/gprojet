namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>
/// Couverture des exigences courantes (hors rejetées et obsolètes) par les cas de test actifs : <see cref="Pourcentage"/> = couvertes / total
/// (arrondi à 0,1 ; 0 sans exigence). Passées et en échec sont comptées parmi les couvertes.
/// </summary>
public sealed record CouvertureExigencesDto(int Total, int Couvertes, int Passees, int EnEchec, decimal Pourcentage, IReadOnlyList<LigneCouvertureDto> Lignes);
