using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Entities.Exigences;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Exigences;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class TracabiliteMapper
{
    public static partial TrouTracabiliteDto VersDto(TrouTracabilite trou);

    public static partial TypeDeTrouTracabilite VersDto(TypeTrouTracabilite type);

    public static partial TypeDeExigence VersDto(TypeExigence type);

    public static partial StatutDeExigence VersDto(StatutExigence statut);

    [MapperIgnoreSource(nameof(LienTrace.ExigenceId))]
    [MapperIgnoreSource(nameof(LienTrace.Type))]
    [MapProperty(nameof(LienTrace.CibleId), nameof(ElementTraceDto.Id))]
    public static partial ElementTraceDto VersDto(LienTrace lien);
}
