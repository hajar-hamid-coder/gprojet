using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Entities.Exigences;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Exigences;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class ExigenceMapper
{
    public static partial ExigenceDto VersDto(Exigence exigence);

    public static partial TypeExigence VersEntite(TypeDeExigence type);

    public static partial PrioriteExigence VersEntite(PrioriteDeExigence priorite);
}
