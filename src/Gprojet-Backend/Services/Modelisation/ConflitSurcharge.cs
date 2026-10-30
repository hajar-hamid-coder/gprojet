namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Écart entre une surcharge manuelle conservée (<c>est_surchargee</c>) et la valeur recalculée depuis le MCD. <see cref="Element"/> : TABLE ou COLONNE ;
/// <see cref="Champ"/> : propriété en écart (nom, schema_bd, type_physique…) ou <c>source</c> quand l'élément n'a plus de source dans le MCD
/// (valeur recalculée nulle).
/// </summary>
public sealed record ConflitSurcharge(string Element, Guid ElementId, string Nom, string Champ, string? ValeurSurchargee, string? ValeurRecalculee);
