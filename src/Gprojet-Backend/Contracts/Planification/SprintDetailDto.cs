namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Sprint avec son équipe et son backlog.</summary>
public sealed record SprintDetailDto(SprintDto Sprint, IReadOnlyList<SprintMembreDto> Membres, IReadOnlyList<SprintTicketDto> Tickets);
