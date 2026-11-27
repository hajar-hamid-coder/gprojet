namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Point de rétrospective ; <see cref="TicketId"/> est le ticket créé à partir d'une action.</summary>
public sealed record PointRetrospectiveDto(Guid Id, TypeDePointRetrospective TypePoint, string Texte, Guid? AuteurId, Guid? TicketId);
