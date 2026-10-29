using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Orchestration.Temps;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Temps;

/// <summary>Validation des feuilles de temps par les chefs (et délégataires), verrouillage de période et consolidation (H-118).</summary>
[ApiController]
[Route("api/temps")]
public sealed class ValidationsTempsController(ValidationTempsOrchestrator orchestrateur) : ControllerBase
{
    /// <summary>Feuilles soumises que l'utilisateur courant peut valider.</summary>
    [HttpGet("validations")]
    public async Task<ActionResult<IReadOnlyList<FeuilleAValiderDto>>> Lister(CancellationToken ct) =>
        Ok(await orchestrateur.ListerAValiderAsync(ct));

    [HttpGet("validations/{id:guid}")]
    public async Task<ActionResult<FeuilleTempsDto>> Obtenir(Guid id, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(id, ct));

    [HttpPost("validations/{id:guid}/decision")]
    public async Task<IActionResult> Decider(Guid id, DeciderFeuilleTempsDto dto, CancellationToken ct)
    {
        await orchestrateur.DeciderAsync(id, dto, ct);
        return NoContent();
    }

    [HttpPost("verrouillages")]
    public async Task<ActionResult<ResultatVerrouillageDto>> Verrouiller(VerrouillerPeriodeDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.VerrouillerAsync(dto, ct));

    /// <summary>Heures validées de la période [debut, fin], sous les divisions et directions pilotées par l'utilisateur.</summary>
    [HttpGet("consolidation")]
    public async Task<ActionResult<IReadOnlyList<LigneConsolidationTempsDto>>> Consolider([FromQuery] DateOnly debut, [FromQuery] DateOnly fin, CancellationToken ct) =>
        Ok(await orchestrateur.ConsoliderAsync(new VerrouillerPeriodeDto(debut, fin), ct));
}
