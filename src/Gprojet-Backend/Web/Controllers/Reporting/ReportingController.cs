using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Reporting;
using Gprojet.Backend.Orchestration.Reporting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Reporting;

/// <summary>Reporting hiérarchique : indicateurs par rôle, bornés au périmètre (H-131).</summary>
[ApiController]
[Route("api/reporting")]
public sealed class ReportingController(ReportingOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("directeur")]
    [Authorize(Policy = RolesApplication.PolitiquePortefeuilleDirection)]
    public async Task<ActionResult<TableauDeBordDirecteurDto>> TableauDeBordDirecteur(CancellationToken ct) =>
        Ok(await orchestrateur.TableauDeBordDirecteurAsync(ct));
}
