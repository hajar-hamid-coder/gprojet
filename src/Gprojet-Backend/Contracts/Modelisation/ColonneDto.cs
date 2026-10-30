namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Colonne du MLD persisté ; <see cref="AttributSourceId"/> : attribut source (null pour une colonne technique ou une FK).</summary>
public sealed record ColonneDto(
    Guid Id,
    Guid? AttributSourceId,
    string Nom,
    string TypePhysique,
    bool EstNullable,
    bool EstClePrimaire,
    string? ValeurDefaut,
    short Ordre,
    bool EstSurchargee);
