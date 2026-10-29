using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Planification;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class TicketMapper
{
    [MapProperty(nameof(Ticket.VersionLigne), nameof(TicketDto.Version))]
    public static partial TicketDto VersDto(Ticket ticket);

    [MapProperty(nameof(LienTicket.VersionLigne), nameof(LienTicketDto.Version))]
    public static partial LienTicketDto VersDto(LienTicket lien);

    public static partial TypeLienTicket VersEntite(TypeDeLienTicket type);
}
