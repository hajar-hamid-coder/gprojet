using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>Phases et livrables d'un projet. Projet hors périmètre : 404 (PeutVoirProjet) ; droit d'écriture contrôlé par le cas d'usage (403).</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/phases")]
public sealed class PhasesController(PhaseOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PhaseDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpPost]
    public async Task<ActionResult<PhaseDto>> Creer(Guid projetId, SaisiePhaseDto dto, CancellationToken ct)
    {
        var phase = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/phases", phase);
    }

    [HttpPut("{phaseId:guid}")]
    public async Task<ActionResult<PhaseDto>> Modifier(Guid projetId, Guid phaseId, SaisiePhaseDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, phaseId, dto, ct));

    [HttpPut("{phaseId:guid}/ordre")]
    public async Task<ActionResult<IReadOnlyList<PhaseDto>>> Deplacer(Guid projetId, Guid phaseId, DeplacerPhaseDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DeplacerAsync(projetId, phaseId, dto, ct));

    [HttpDelete("{phaseId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid phaseId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, phaseId, ct);
        return NoContent();
    }

    [HttpPost("{phaseId:guid}/livrables")]
    public async Task<ActionResult<LivrableDto>> AjouterLivrable(Guid projetId, Guid phaseId, SaisieLivrableDto dto, CancellationToken ct)
    {
        var livrable = await orchestrateur.AjouterLivrableAsync(projetId, phaseId, dto, ct);
        return Created($"/api/projets/{projetId}/phases", livrable);
    }

    [HttpPut("{phaseId:guid}/livrables/{livrableId:guid}")]
    public async Task<ActionResult<LivrableDto>> ModifierLivrable(Guid projetId, Guid phaseId, Guid livrableId, SaisieLivrableDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierLivrableAsync(projetId, phaseId, livrableId, dto, ct));

    [HttpDelete("{phaseId:guid}/livrables/{livrableId:guid}")]
    public async Task<IActionResult> SupprimerLivrable(Guid projetId, Guid phaseId, Guid livrableId, CancellationToken ct)
    {
        await orchestrateur.SupprimerLivrableAsync(projetId, phaseId, livrableId, ct);
        return NoContent();
    }
}
