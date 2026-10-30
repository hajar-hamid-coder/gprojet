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
    public async Task<ActionResult<TableauDeBordDirecteurDto>> TableauDeBordDirecteur([FromQuery] Guid? entite, CancellationToken ct) =>
        Ok(await orchestrateur.TableauDeBordDirecteurAsync(entite, ct));

    /// <summary>Même forme que le tableau du Directeur ; la liste « Divisions » porte les services de la division.</summary>
    [HttpGet("division")]
    [Authorize(Policy = RolesApplication.PolitiqueTableauDivision)]
    public async Task<ActionResult<TableauDeBordDirecteurDto>> TableauDeBordDivision([FromQuery] Guid? entite, CancellationToken ct) =>
        Ok(await orchestrateur.TableauDeBordDivisionAsync(entite, ct));

    /// <summary>Projets, équipes à constituer, charge par agent, feuilles à valider, tâches à surveiller et tickets en retard du service.</summary>
    [HttpGet("service")]
    [Authorize(Policy = RolesApplication.PolitiqueTableauService)]
    public async Task<ActionResult<TableauDeBordServiceDto>> TableauDeBordService(CancellationToken ct) =>
        Ok(await orchestrateur.TableauDeBordServiceAsync(ct));

    /// <summary>Ses tâches (la première est la prochaine), ses tickets par priorité, son temps de la semaine et ses échéances.</summary>
    [HttpGet("agent")]
    [Authorize(Policy = RolesApplication.PolitiqueTableauAgent)]
    public async Task<ActionResult<TableauDeBordAgentDto>> TableauDeBordAgent(CancellationToken ct) =>
        Ok(await orchestrateur.TableauDeBordAgentAsync(ct));
}
