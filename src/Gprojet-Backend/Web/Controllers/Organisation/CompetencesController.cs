using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Orchestration.Organisation;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Organisation;

/// <summary>Référentiel des compétences (lecture pour tout utilisateur authentifié).</summary>
[ApiController]
[Route("api/organisation/competences")]
public sealed class CompetencesController(CompetenceOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CompetenceDto>>> Lister(CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(ct));
}
