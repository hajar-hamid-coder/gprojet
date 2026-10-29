using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Entities.Temps;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Temps;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class CategorieActiviteMapper
{
    [MapProperty(nameof(CategorieActivite.VersionLigne), nameof(CategorieActiviteDto.Version))]
    public static partial CategorieActiviteDto VersDto(CategorieActivite categorie);
}
