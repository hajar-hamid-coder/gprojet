using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Planification;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class DependanceMapper
{
    [MapProperty(nameof(DependanceTache.VersionLigne), nameof(DependanceDto.Version))]
    public static partial DependanceDto VersDto(DependanceTache dependance);

    public static partial DerogationDto VersDto(DerogationOrdre derogation);

    public static partial TypeLienDependance VersEntite(TypeDeLien type);
}
