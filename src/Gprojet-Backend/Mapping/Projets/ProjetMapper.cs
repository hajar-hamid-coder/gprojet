using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Projets;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class ProjetMapper
{
    [MapProperty(nameof(Projet.VersionLigne), nameof(ProjetDto.Version))]
    public static partial ProjetDto VersDto(Projet projet);

    public static partial PhaseProjetDto VersDto(Phase phase);

    public static partial Priorite VersEntite(PrioriteProjet priorite);

    public static partial Classification VersEntite(ClassificationProjet classification);
}
