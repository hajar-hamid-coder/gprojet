namespace Gprojet.Backend.Services.Temps;

/// <summary>
/// Ligne de la synthèse de charge, en jours-homme (arrondis à 0,01). <paramref name="EcartJ"/> = consommé − estimé ;
/// <paramref name="PctConsomme"/> = consommé / estimé × 100, null sans estimation ; <paramref name="EnAlerte"/> : pourcentage au seuil ou au-delà.
/// </summary>
public sealed record LigneSynthese(
    Guid Id,
    Guid? ParentId,
    string Libelle,
    decimal EstimeJ,
    decimal ConsommeJ,
    decimal ResteJ,
    decimal EcartJ,
    decimal? PctConsomme,
    bool EnAlerte);
