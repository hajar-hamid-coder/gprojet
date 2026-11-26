using Gprojet.Backend.Contracts.Securite;
using Gprojet.Backend.Entities.Securite;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Securite;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class ChecklistSecuriteMapper
{
    public static partial ChecklistSecuriteDto VersDto(ChecklistSecurite checklist);

    public static partial ReferentielSecurite VersEntite(ReferentielDeSecurite referentiel);

    public static partial StatutPointControle VersEntite(StatutDePointControle statut);

    private static partial PointControleDto VersDto(PointControle point);
}
