using Gprojet.Backend.Entities.Conception;

namespace Gprojet.Backend.Services.Conception;

/// <summary>Contraintes effectives d'un champ d'écran (attribut lié + champ) ; voir <see cref="ContraintesChamp"/>.</summary>
public sealed record ContraintesEffectives(
    bool Obligatoire,
    bool ObligatoireHerite,
    int? LongueurMax,
    bool EstUnique,
    string? ValeurMin,
    string? ValeurMax,
    string? Regex,
    Guid? EnumerationId,
    TypeChamp ComposantParDefaut);
