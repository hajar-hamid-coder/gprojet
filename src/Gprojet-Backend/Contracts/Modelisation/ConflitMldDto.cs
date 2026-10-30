namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>
/// Surcharge manuelle conservée à la régénération alors que le MCD donne une autre valeur. <see cref="Element"/> : TABLE ou COLONNE ;
/// <see cref="Champ"/> : nom, schema_bd, type_physique, est_nullable, est_cle_primaire, valeur_defaut, ordre, ou source (l'élément n'a plus de source).
/// </summary>
public sealed record ConflitMldDto(string Element, Guid ElementId, string Nom, string Champ, string? ValeurSurchargee, string? ValeurRecalculee);
