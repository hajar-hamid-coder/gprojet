namespace Gprojet.Backend.Common.Modelisation;

/// <summary>
/// Table d'une base PostgreSQL lue dans son catalogue (rétro-ingénierie, P10-T05) : colonnes dans l'ordre physique, clé primaire, clés étrangères,
/// unicités (contraintes et index uniques sur colonnes, partiels compris, hors expressions) et définitions des CHECK (<c>pg_get_constraintdef</c>).
/// </summary>
public sealed record TableCatalogue(
    string Schema,
    string Nom,
    IReadOnlyList<ColonneCatalogue> Colonnes,
    IReadOnlyList<string> ClePrimaire,
    IReadOnlyList<CleEtrangereCatalogue> ClesEtrangeres,
    IReadOnlyList<UniciteCatalogue> Unicites,
    IReadOnlyList<string> Checks);
