namespace Gprojet.Backend.Contracts.Organisation;

/// <param name="DemiJournee">Absence d'une demi-journée (une seule journée, comptée pour 0,5 jour ouvré).</param>
public sealed record AbsenceDto(
    Guid Id,
    Guid AgentId,
    DateOnly DateDebut,
    DateOnly DateFin,
    TypeAbsenceDto Type,
    bool DemiJournee,
    string? Commentaire,
    uint Version);
