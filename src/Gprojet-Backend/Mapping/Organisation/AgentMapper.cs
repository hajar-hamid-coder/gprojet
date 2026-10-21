using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Organisation;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)] // le sub Keycloak et les colonnes d'audit n'ont volontairement pas de DTO
public static partial class AgentMapper
{
    [MapProperty(nameof(Agent.VersionLigne), nameof(AgentDto.Version))]
    [MapProperty(nameof(Agent.AgentCompetences), nameof(AgentDto.Competences))]
    public static partial AgentDto VersDto(Agent agent);

    public static partial AgentCompetenceDto VersDto(AgentCompetence competence);

    public static partial RattachementDto VersDto(Rattachement rattachement);
}
