namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Passage du ticket au statut <see cref="StatutVersId"/> (transition du workflow de son type, permise à l'acteur).</summary>
public sealed record TransiterTicketDto(Guid StatutVersId, uint Version);
