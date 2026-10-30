namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Colonne du MLD calculé, avec sa source MCD : attribut (<see cref="AttributSourceId"/>), patte dont l'entité est référencée par une FK
/// (<see cref="PatteSourceId"/>), ou aucune pour une colonne technique (id, audit, suppression logique, discriminant TPH).
/// </summary>
public sealed record ColonneCalculee(
    string Nom,
    string TypePhysique,
    bool EstNullable,
    bool EstClePrimaire,
    string? ValeurDefaut,
    short Ordre,
    Guid? AttributSourceId,
    Guid? PatteSourceId);
