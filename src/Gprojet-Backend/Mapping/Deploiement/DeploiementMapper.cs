using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Services.Deploiement;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Deploiement;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class DeploiementMapper
{
    [MapProperty(nameof(ExecutionDeploiement.Environnement) + "." + nameof(Environnement.Nom), nameof(DeploiementDto.EnvironnementNom))]
    [MapProperty(nameof(ExecutionDeploiement.Environnement) + "." + nameof(Environnement.TypeEnvironnement), nameof(DeploiementDto.TypeEnvironnement))]
    [MapProperty(nameof(ExecutionDeploiement.TicketsInclus), nameof(DeploiementDto.TicketsInclus), Use = nameof(Decouper))]
    [MapperIgnoreTarget(nameof(DeploiementDto.DeployeParLibelle))] // renseigné par le cas d'usage
    public static partial DeploiementDto VersDto(ExecutionDeploiement execution);

    [MapperIgnoreTarget(nameof(IndicateursDoraDto.EnvironnementId))]
    [MapperIgnoreTarget(nameof(IndicateursDoraDto.EnvironnementNom))]
    public static partial IndicateursDoraDto VersDto(IndicateursDora indicateurs);

    private static string[] Decouper(string? tickets) =>
        string.IsNullOrEmpty(tickets) ? [] : tickets.Split(',', StringSplitOptions.RemoveEmptyEntries);
}
