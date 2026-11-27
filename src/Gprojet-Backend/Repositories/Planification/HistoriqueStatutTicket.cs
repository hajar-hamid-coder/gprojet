namespace Gprojet.Backend.Repositories.Planification;

/// <summary>Changement de statut d'un ticket relevé dans l'historique d'audit : <see cref="Instant"/> et statut atteint.</summary>
public sealed record HistoriqueStatutTicket(Guid TicketId, DateTimeOffset Instant, Guid StatutId);
