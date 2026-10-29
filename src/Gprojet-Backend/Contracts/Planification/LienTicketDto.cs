namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Lien orienté entre deux tickets du projet : <see cref="SourceId"/> « type de lien » <see cref="CibleId"/>.</summary>
public sealed record LienTicketDto(Guid Id, Guid SourceId, Guid CibleId, TypeDeLienTicket TypeLien, uint Version);
