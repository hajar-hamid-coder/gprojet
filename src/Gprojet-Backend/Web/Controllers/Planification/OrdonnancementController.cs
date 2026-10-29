using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>Dépendances entre tâches, démarrage contrôlé et dérogations. Projet hors périmètre : 404 (PeutVoirProjet).</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}")]
public sealed class OrdonnancementController(OrdonnancementOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("dependances")]
    public async Task<ActionResult<IReadOnlyList<DependanceDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpPost("dependances")]
    public async Task<ActionResult<DependanceDto>> Creer(Guid projetId, SaisieDependanceDto dto, CancellationToken ct)
    {
        var dependance = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/dependances", dependance);
    }

    [HttpPut("dependances/{dependanceId:guid}")]
    public async Task<ActionResult<DependanceDto>> Modifier(Guid projetId, Guid dependanceId, SaisieDependanceDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, dependanceId, dto, ct));

    [HttpDelete("dependances/{dependanceId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid dependanceId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, dependanceId, ct);
        return NoContent();
    }

    [HttpPost("taches/{tacheId:guid}/demarrage")]
    public async Task<ActionResult<TacheDto>> Demarrer(Guid projetId, Guid tacheId, DemarrerTacheDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DemarrerAsync(projetId, tacheId, dto, ct));

    /// <summary>Clôture : 409 tant qu'un ticket bloquant est ouvert, 422 si le workflow ou les droits de transition l'interdisent.</summary>
    [HttpPost("taches/{tacheId:guid}/cloture")]
    public async Task<ActionResult<TacheDto>> Terminer(Guid projetId, Guid tacheId, CloreTacheDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.TerminerAsync(projetId, tacheId, dto, ct));

    [HttpGet("taches/{tacheId:guid}/derogations")]
    public async Task<ActionResult<IReadOnlyList<DerogationDto>>> ListerDerogations(Guid projetId, Guid tacheId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerDerogationsAsync(projetId, tacheId, ct));
}
