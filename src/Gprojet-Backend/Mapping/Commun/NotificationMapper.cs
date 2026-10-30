using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Commun;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class NotificationMapper
{
    public static partial NotificationDto VersDto(Notification notification);
}
