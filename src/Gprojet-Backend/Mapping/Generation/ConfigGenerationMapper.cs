using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Entities.Modelisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Generation;

/// <summary>Configuration de génération : entité vers DTO (le jeton <c>VersionLigne</c> devient <c>Version</c>).</summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class ConfigGenerationMapper
{
    [MapProperty(nameof(ConfigGeneration.VersionLigne), nameof(ConfigGenerationDto.Version))]
    public static partial ConfigGenerationDto VersDto(ConfigGeneration config);
}
