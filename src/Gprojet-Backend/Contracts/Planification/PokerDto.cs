namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Planning poker d'un ticket de sprint ; minimum, maximum, moyenne et médiane n'existent qu'une fois les votes révélés.</summary>
public sealed record PokerDto(
    Guid TicketId,
    bool Revele,
    decimal? Points,
    IReadOnlyList<VotePokerDto> Votes,
    decimal? Minimum,
    decimal? Maximum,
    decimal? Moyenne,
    decimal? Mediane);
