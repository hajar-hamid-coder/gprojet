using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Commun;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class AbonnementMapper
{
    public static partial AbonnementDto VersDto(Abonnement abonnement);
}
