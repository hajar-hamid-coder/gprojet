using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Orchestration.Projets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Projets;

/// <summary>
/// Jalons et registre RAID d'un projet. Projet hors périmètre : 404 (PeutVoirProjet). Pas de garde de capacité : les membres
/// actifs de l'équipe écrivent aussi ; le droit d'écriture est contrôlé par le cas d'usage (403).
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}")]
public sealed class SuiviProjetController(SuiviProjetOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("jalons")]
    public async Task<ActionResult<IReadOnlyList<JalonDto>>> ListerJalons(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerJalonsAsync(projetId, ct));

    [HttpPost("jalons")]
    public async Task<ActionResult<JalonDto>> CreerJalon(Guid projetId, SaisieJalonDto dto, CancellationToken ct)
    {
        var jalon = await orchestrateur.CreerJalonAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/jalons", jalon);
    }

    [HttpPut("jalons/{jalonId:guid}")]
    public async Task<ActionResult<JalonDto>> ModifierJalon(Guid projetId, Guid jalonId, SaisieJalonDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierJalonAsync(projetId, jalonId, dto, ct));

    [HttpDelete("jalons/{jalonId:guid}")]
    public async Task<IActionResult> SupprimerJalon(Guid projetId, Guid jalonId, CancellationToken ct)
    {
        await orchestrateur.SupprimerJalonAsync(projetId, jalonId, ct);
        return NoContent();
    }

    [HttpGet("raid")]
    public async Task<ActionResult<IReadOnlyList<ElementRaidDto>>> ListerRaid(Guid projetId, [FromQuery] TypeDeRaid? type, [FromQuery] StatutDeRaid? statut, CancellationToken ct) =>
        Ok(await orchestrateur.ListerRaidAsync(projetId, type, statut, ct));

    [HttpPost("raid")]
    public async Task<ActionResult<ElementRaidDto>> CreerRaid(Guid projetId, SaisieRaidDto dto, CancellationToken ct)
    {
        var element = await orchestrateur.CreerRaidAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/raid", element);
    }

    [HttpPut("raid/{elementId:guid}")]
    public async Task<ActionResult<ElementRaidDto>> ModifierRaid(Guid projetId, Guid elementId, SaisieRaidDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierRaidAsync(projetId, elementId, dto, ct));

    [HttpDelete("raid/{elementId:guid}")]
    public async Task<IActionResult> SupprimerRaid(Guid projetId, Guid elementId, CancellationToken ct)
    {
        await orchestrateur.SupprimerRaidAsync(projetId, elementId, ct);
        return NoContent();
    }
}
