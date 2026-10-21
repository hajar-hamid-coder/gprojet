using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Organisation;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class CompetenceMapper
{
    public static partial CompetenceDto VersDto(Competence competence);
}
