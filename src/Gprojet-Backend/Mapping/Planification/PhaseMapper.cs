using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Planification;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class PhaseMapper
{
    [MapProperty(nameof(Phase.VersionLigne), nameof(PhaseDto.Version))]
    public static partial PhaseDto VersDto(Phase phase);

    [MapProperty(nameof(Livrable.VersionLigne), nameof(LivrableDto.Version))]
    public static partial LivrableDto VersDto(Livrable livrable);

    [MapProperty(nameof(ValidationPhase.CreeLe), nameof(ValidationPhaseDto.DemandeeLe))]
    public static partial ValidationPhaseDto VersDto(ValidationPhase validation);
}
