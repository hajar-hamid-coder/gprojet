using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>
/// Règles d'automatisation d'un projet (« Quand / Si / Alors ») et leur journal d'exécution. Projet hors périmètre ou règle d'un autre projet : 404 ;
/// gestion réservée au chef de projet et au chef de l'entité détentrice : 403 sinon.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/automatisations")]
public sealed class AutomatisationsController(AutomatisationOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RegleAutomatisationDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpGet("executions")]
    public async Task<ActionResult<IReadOnlyList<ExecutionAutomatisationDto>>> Executions(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerExecutionsAsync(projetId, ct));

    [HttpPost]
    public async Task<ActionResult<RegleAutomatisationDto>> Creer(Guid projetId, SaisieRegleAutomatisationDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.CreerAsync(projetId, dto, ct));

    [HttpPut("{regleId:guid}")]
    public async Task<ActionResult<RegleAutomatisationDto>> Modifier(Guid projetId, Guid regleId, SaisieRegleAutomatisationDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, regleId, dto, ct));

    [HttpDelete("{regleId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid regleId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, regleId, ct);
        return NoContent();
    }
}
