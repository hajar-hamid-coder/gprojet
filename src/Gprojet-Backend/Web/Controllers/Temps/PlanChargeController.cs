using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Orchestration.Temps;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Temps;

/// <summary>Plan de charge et taux d'occupation par agent, service, division ou direction (H-122).</summary>
[ApiController]
[Route("api/temps/plan-de-charge")]
public sealed class PlanChargeController(PlanChargeOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LignePlanChargeDto>>> Lire(
        [FromQuery] DateOnly debut, [FromQuery] DateOnly fin, [FromQuery] NiveauDePlanCharge niveau = NiveauDePlanCharge.Agent, [FromQuery] Guid? entiteId = null, CancellationToken ct = default) =>
        Ok(await orchestrateur.LireAsync(new DemandePlanChargeDto(debut, fin, niveau, entiteId), ct));
}
