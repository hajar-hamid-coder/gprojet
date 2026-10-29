using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>Planning par le chemin critique (dates prévues, marges, criticité). Projet hors périmètre : 404 (PeutVoirProjet).</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/planning")]
public sealed class PlanningController(PlanningOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PlanningTacheDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpPost("recalcul")]
    public async Task<ActionResult<IReadOnlyList<PlanningTacheDto>>> Recalculer(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.RecalculerAsync(projetId, ct));
}
