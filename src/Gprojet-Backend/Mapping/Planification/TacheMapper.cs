using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Planification;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class TacheMapper
{
    [MapProperty(nameof(Tache.VersionLigne), nameof(TacheDto.Version))]
    public static partial TacheDto VersDto(Tache tache);

    public static partial PlanningTacheDto VersPlanningDto(Tache tache);
}
