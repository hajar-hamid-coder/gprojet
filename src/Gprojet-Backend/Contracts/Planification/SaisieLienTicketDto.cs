namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Lien du ticket courant (source) vers <see cref="CibleId"/>, un autre ticket du même projet.</summary>
public sealed record SaisieLienTicketDto(Guid CibleId, TypeDeLienTicket TypeLien);
