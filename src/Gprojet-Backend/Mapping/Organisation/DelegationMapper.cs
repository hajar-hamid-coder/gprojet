using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Organisation;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class DelegationMapper
{
    [MapProperty(nameof(Delegation.VersionLigne), nameof(DelegationDto.Version))]
    public static partial DelegationDto VersDto(Delegation delegation);
}
