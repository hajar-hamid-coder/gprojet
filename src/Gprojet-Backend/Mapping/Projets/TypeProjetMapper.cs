using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Projets;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Projets;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class TypeProjetMapper
{
    [MapProperty(nameof(TypeProjet.VersionLigne), nameof(TypeProjetDto.Version))]
    public static partial TypeProjetDto VersDto(TypeProjet type);

    [MapProperty(nameof(ModelePhase.VersionLigne), nameof(ModelePhaseDto.Version))]
    public static partial ModelePhaseDto VersDto(ModelePhase modele);

    public static partial ModeEnchainement VersEntite(ModeEnchainementPhase mode);
}
