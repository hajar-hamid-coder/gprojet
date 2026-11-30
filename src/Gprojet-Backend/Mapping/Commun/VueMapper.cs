using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Organisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Commun;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class VueMapper
{
    [MapProperty(nameof(VueEnregistree.Agent), nameof(VueDto.ProprietaireNom), Use = nameof(NomAgent))]
    public static partial VueDto VersDto(VueEnregistree vue, bool estProprietaire);

    public static partial LigneVueDto VersDto(LigneVue ligne);

    public static partial CibleDeVue VersDto(CibleVue cible);

    public static partial CibleVue VersEntite(CibleDeVue cible);

    private static string NomAgent(Agent agent) => $"{agent.Prenom} {agent.Nom}";
}
