using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Qualite;
using Gprojet.Backend.Entities.Qualite;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Qualite;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class RecetteMapper
{
    [MapperIgnoreTarget(nameof(PlanTestDto.NombreCas))]
    public static partial PlanTestDto VersDto(PlanTest plan);

    public static PlanTestDto VersDto(PlanTest plan, int nombreCas) => VersDto(plan) with { NombreCas = nombreCas };

    public static partial CasTestDto VersDto(CasTest cas);

    public static partial CampagneTestDto VersDto(CampagneTest campagne);

    public static partial ExecutionTestDto VersDto(ExecutionTest execution);

    public static partial CouvertureExigencesDto VersDto(ResultatCouverture couverture);

    public static partial StatutPlanTest VersEntite(StatutDePlanTest statut);

    public static partial StatutCasTest VersEntite(StatutDeCasTest statut);

    public static partial TypeCasTest VersEntite(TypeDeCasTest type);

    public static partial TypeCampagne VersEntite(TypeDeCampagne type);

    public static partial StatutExecutionTest VersEntite(StatutDExecutionTest statut);

    public static partial Entities.Projets.Priorite VersEntite(Contracts.Projets.PrioriteProjet priorite);
}
