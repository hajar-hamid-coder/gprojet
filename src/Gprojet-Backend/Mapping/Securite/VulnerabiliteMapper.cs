using Gprojet.Backend.Contracts.Securite;
using Gprojet.Backend.Entities.Securite;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Securite;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class VulnerabiliteMapper
{
    public static partial VulnerabiliteDto VersDto(Vulnerabilite vulnerabilite);

    public static partial SourceVulnerabilite VersEntite(SourceDeVulnerabilite source);
}
