using Gprojet.Backend.Contracts.Organisation;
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

    /// <summary>Exige les navigations EntiteSource et EntiteCible chargées (libellés aplatis).</summary>
    public static partial AffectationDto VersDto(AffectationProjet affectation);

    [MapperIgnoreTargetValue(NiveauOrganigramme.Direction)] // une cible n'est jamais une direction
    private static partial NiveauOrganigramme VersDto(NiveauCible niveau);

    public static partial Priorite VersEntite(PrioriteProjet priorite);

    public static partial Classification VersEntite(ClassificationProjet classification);
}
