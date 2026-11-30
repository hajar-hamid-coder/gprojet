using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Commun;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class RechercheMapper
{
    public static partial ResultatRechercheDto VersDto(ResultatRecherche resultat);
}
