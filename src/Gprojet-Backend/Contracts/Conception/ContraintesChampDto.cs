namespace Gprojet.Backend.Contracts.Conception;

/// <summary>
/// Contraintes effectives d'un champ : celles de l'attribut du modèle lié (héritées, lecture seule) combinées à celles du champ.
/// <see cref="ObligatoireHerite"/> : l'obligation vient de l'attribut (le champ ne peut pas la relâcher).
/// </summary>
public sealed record ContraintesChampDto(
    bool Obligatoire,
    bool ObligatoireHerite,
    int? LongueurMax,
    bool EstUnique,
    string? ValeurMin,
    string? ValeurMax,
    string? Regex,
    Guid? EnumerationId,
    TypeDeChamp ComposantParDefaut);
