using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Services.Planification;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Planification;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class BaselineMapper
{
    public static partial BaselineDto VersDto(Baseline baseline);

    [MapProperty("Tache.CodeWbs", nameof(BaselineTacheDto.CodeWbs))]
    [MapProperty("Tache.Titre", nameof(BaselineTacheDto.Titre))]
    public static partial BaselineTacheDto VersDto(BaselineTache ligne);

    public static partial PhotoPlanningDto VersDto(PhotoPlanning photo);

    public static partial LigneComparaisonDto VersDto(LigneComparaison ligne);
}
