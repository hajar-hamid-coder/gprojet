namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Sprint avec sa capacité (somme des disponibilités des membres, en jours-homme) et ses points engagés (somme des points des tickets) ;
/// <see cref="PointsTermines"/> n'existe qu'une fois le sprint clôturé (les points engagés sont alors ceux figés à la clôture).
/// </summary>
public sealed record SprintDto(
    Guid Id,
    Guid ProjetId,
    Guid PhaseId,
    int Numero,
    string Nom,
    string? Objectif,
    DateOnly DateDebut,
    DateOnly DateFin,
    StatutDeSprint Statut,
    decimal CapaciteJh,
    decimal PointsEngages,
    decimal? PointsTermines,
    uint Version);
