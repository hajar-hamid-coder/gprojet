using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Entities.Temps;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Temps;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class ChronometreMapper
{
    public static partial ChronometreDto VersDto(Chronometre chronometre);
}
