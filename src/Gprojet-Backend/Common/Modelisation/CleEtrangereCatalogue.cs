namespace Gprojet.Backend.Common.Modelisation;

/// <summary>Clé étrangère lue dans le catalogue ; <see cref="SurSuppression"/> : CASCADE, RESTRICT, SET NULL, SET DEFAULT ou NO ACTION.</summary>
public sealed record CleEtrangereCatalogue(
    string Nom,
    IReadOnlyList<string> Colonnes,
    string SchemaCible,
    string TableCible,
    IReadOnlyList<string> ColonnesCibles,
    string SurSuppression);
