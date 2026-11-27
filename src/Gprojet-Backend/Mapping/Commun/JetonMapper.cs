using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Commun;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class JetonMapper
{
    public static partial JetonDto VersDto(JetonAcces jeton);

    public static partial PorteeJetonAcces VersEntite(PorteeJeton portee);

    /// <summary>Jeton porteur de la saisie (ni empreinte, ni préfixe, ni expiration : posés par le service).</summary>
    public static JetonAcces VersEntite(SaisieJetonDto dto, Guid agentId) =>
        new() { AgentId = agentId, Nom = dto.Nom.Trim(), Portee = VersEntite(dto.Portee) };

    public static partial PorteeJeton VersDto(PorteeJetonAcces portee);
}
