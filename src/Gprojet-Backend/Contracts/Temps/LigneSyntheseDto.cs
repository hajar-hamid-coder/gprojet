namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Charge d'un projet, d'une phase ou d'une tâche en jours-homme ; écart = consommé − estimé ; % absent sans estimation.</summary>
public sealed record LigneSyntheseDto(
    Guid Id,
    Guid? ParentId,
    string Libelle,
    decimal EstimeJ,
    decimal ConsommeJ,
    decimal ResteJ,
    decimal EcartJ,
    decimal? PctConsomme,
    bool EnAlerte);
