namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Matrice de traçabilité d'un projet : lignes par exigence courante (numéro croissant), couverture par colonne, nombre total de trous.</summary>
public sealed record MatriceTracabiliteDto(Guid ProjetId, IReadOnlyList<LigneTracabiliteDto> Lignes, IReadOnlyList<CouvertureColonneDto> Colonnes, int NombreTrous);
