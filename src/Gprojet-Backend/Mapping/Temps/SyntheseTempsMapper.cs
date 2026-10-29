using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Services.Temps;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Temps;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class SyntheseTempsMapper
{
    public static partial SyntheseTempsDto VersDto(SyntheseCalculee synthese);
}
