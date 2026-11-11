namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>
/// Couverture d'une colonne : exigences concernées (prises en compte et pour lesquelles la colonne s'applique) et couvertes (au moins un maillon).
/// <c>Disponible</c> faux : maillon pas encore modélisé (affiché « non disponible », hors détection des trous).
/// </summary>
public sealed record CouvertureColonneDto(ColonneTracabilite Colonne, bool Disponible, int Concernees, int Couvertes);
