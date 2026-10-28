namespace Gprojet.Backend.Contracts.Planification;

public sealed record LivrableDto(
    Guid Id,
    Guid PhaseId,
    string Libelle,
    string? Description,
    StatutDeLivrable Statut,
    DateOnly? DatePrevue,
    DateOnly? DateLivraison,
    uint Version);
