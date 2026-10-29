using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Services.Temps;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Temps;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class PlanChargeMapper
{
    public static partial LignePlanChargeDto VersDto(LignePlanCharge ligne);

    public static partial NiveauPlanCharge VersService(NiveauDePlanCharge niveau);
}
