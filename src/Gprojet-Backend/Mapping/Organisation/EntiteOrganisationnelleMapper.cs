using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Organisation;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)] // colonnes d'audit de l'entité volontairement absentes du DTO
public static partial class EntiteOrganisationnelleMapper
{
    [MapProperty(nameof(EntiteOrganisationnelle.VersionLigne), nameof(EntiteOrganisationnelleDto.Version))]
    public static partial EntiteOrganisationnelleDto VersDto(EntiteOrganisationnelle entite);

    public static partial NiveauEntite VersEntite(NiveauOrganigramme niveau);
}
