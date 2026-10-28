using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>Tâches d'un projet. Projet hors périmètre : 404 (PeutVoirProjet) ; droit d'écriture contrôlé par le cas d'usage (403).</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/taches")]
public sealed class TachesController(TacheOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TacheDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpPost]
    public async Task<ActionResult<TacheDto>> Creer(Guid projetId, SaisieTacheDto dto, CancellationToken ct)
    {
        var tache = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/taches", tache);
    }

    [HttpPut("{tacheId:guid}")]
    public async Task<ActionResult<TacheDto>> Modifier(Guid projetId, Guid tacheId, SaisieTacheDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, tacheId, dto, ct));

    [HttpPut("{tacheId:guid}/ordre")]
    public async Task<ActionResult<IReadOnlyList<TacheDto>>> Deplacer(Guid projetId, Guid tacheId, DeplacerTacheDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DeplacerAsync(projetId, tacheId, dto, ct));

    [HttpDelete("{tacheId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid tacheId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, tacheId, ct);
        return NoContent();
    }
}
