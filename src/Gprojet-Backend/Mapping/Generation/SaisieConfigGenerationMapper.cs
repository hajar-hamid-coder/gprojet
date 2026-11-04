using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Entities.Modelisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Generation;

/// <summary>Saisie de configuration vers une entité transitoire (le jeton <c>Version</c> est appliqué par le repository, jamais copié).</summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Source, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class SaisieConfigGenerationMapper
{
    [MapperIgnoreSource(nameof(SaisieConfigGenerationDto.Version))]
    public static partial ConfigGeneration VersEntite(SaisieConfigGenerationDto saisie);
}
