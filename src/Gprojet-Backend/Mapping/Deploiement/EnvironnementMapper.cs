using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Backend.Entities.Deploiement;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Deploiement;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class EnvironnementMapper
{
    [MapProperty(nameof(Environnement.VersionLigne), nameof(EnvironnementDto.Version))]
    [MapperIgnoreTarget(nameof(EnvironnementDto.ResponsableLibelle))] // renseigné par la liste
    [MapperIgnoreTarget(nameof(EnvironnementDto.Etat))]
    public static partial EnvironnementDto VersDto(Environnement environnement);

    public static partial TypeEnvironnement VersEntite(TypeDeEnvironnement type);
}
