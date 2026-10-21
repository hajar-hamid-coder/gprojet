using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Organisation;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class JourFerieMapper
{
    [MapProperty(nameof(JourFerie.VersionLigne), nameof(JourFerieDto.Version))]
    public static partial JourFerieDto VersDto(JourFerie jour);
}
