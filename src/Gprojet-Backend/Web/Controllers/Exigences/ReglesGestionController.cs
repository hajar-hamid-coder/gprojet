using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Orchestration.Exigences;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Exigences;

/// <summary>Règles de gestion d'un projet (RG-nnn). Projet hors périmètre : 404 ; observateur : 403.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/regles-gestion")]
public sealed class ReglesGestionController(ReferentielExigencesOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RegleGestionDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerReglesAsync(projetId, ct));

    [HttpPost]
    public async Task<ActionResult<RegleGestionDto>> Creer(Guid projetId, SaisieRegleGestionDto dto, CancellationToken ct)
    {
        var regle = await orchestrateur.CreerRegleAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/regles-gestion", regle);
    }

    [HttpPut("{regleId:guid}")]
    public async Task<ActionResult<RegleGestionDto>> Modifier(Guid projetId, Guid regleId, SaisieRegleGestionDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierRegleAsync(projetId, regleId, dto, ct));

    [HttpDelete("{regleId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid regleId, CancellationToken ct)
    {
        await orchestrateur.SupprimerRegleAsync(projetId, regleId, ct);
        return NoContent();
    }
}
