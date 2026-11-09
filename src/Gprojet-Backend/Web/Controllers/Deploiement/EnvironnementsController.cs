using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Backend.Orchestration.Deploiement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Deploiement;

/// <summary>
/// Environnements d'un projet. Projet hors périmètre : 404 (PeutVoirProjet). Le droit d'écriture est contrôlé par le cas d'usage
/// (observateur : 403).
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/environnements")]
public sealed class EnvironnementsController(EnvironnementOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EnvironnementDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpPost]
    public async Task<ActionResult<EnvironnementDto>> Creer(Guid projetId, SaisieEnvironnementDto dto, CancellationToken ct)
    {
        var environnement = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/environnements", environnement);
    }

    [HttpPut("{environnementId:guid}")]
    public async Task<ActionResult<EnvironnementDto>> Modifier(Guid projetId, Guid environnementId, SaisieEnvironnementDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, environnementId, dto, ct));

    [HttpDelete("{environnementId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid environnementId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, environnementId, ct);
        return NoContent();
    }
}
