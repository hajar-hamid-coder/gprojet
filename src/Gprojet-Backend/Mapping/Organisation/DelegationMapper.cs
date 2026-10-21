using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Organisation;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class DelegationMapper
{
    [MapProperty(nameof(Delegation.VersionLigne), nameof(DelegationDto.Version))]
    [MapProperty(nameof(Delegation.Delegant), nameof(DelegationDto.DelegantNom), Use = nameof(NomComplet))]
    [MapProperty(nameof(Delegation.Delegataire), nameof(DelegationDto.DelegataireNom), Use = nameof(NomComplet))]
    [MapProperty(nameof(Delegation.Entite), nameof(DelegationDto.EntiteLibelle), Use = nameof(LibelleEntite))]
    public static partial DelegationDto VersDto(Delegation delegation);

    private static string NomComplet(Agent agent) => $"{agent.Prenom} {agent.Nom}";

    private static string LibelleEntite(EntiteOrganisationnelle entite) => entite.Libelle;
}
