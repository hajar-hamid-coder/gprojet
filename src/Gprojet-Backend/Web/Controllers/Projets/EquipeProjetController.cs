using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Orchestration.Projets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Projets;

/// <summary>
/// Équipe d'un projet. Projet hors périmètre : 404 (PeutVoirProjet, évaluée d'abord) ; écriture : PeutGererEquipe (403), le cas
/// d'usage vérifiant ensuite que l'acteur gère le service porteur. La réponse d'un ajout ou d'une modification porte l'avertissement de surcharge éventuel.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}")]
public sealed class EquipeProjetController(EquipeProjetOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("membres")]
    public async Task<ActionResult<IReadOnlyList<MembreProjetDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpPost("membres")]
    [Authorize(Policy = RolesApplication.PolitiquePeutGererEquipe)]
    public async Task<ActionResult<MembreProjetDto>> Ajouter(Guid projetId, AjouterMembreDto dto, CancellationToken ct)
    {
        var membre = await orchestrateur.AjouterAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/membres", membre);
    }

    [HttpPut("membres/{membreId:guid}")]
    [Authorize(Policy = RolesApplication.PolitiquePeutGererEquipe)]
    public async Task<ActionResult<MembreProjetDto>> Modifier(Guid projetId, Guid membreId, ModifierMembreDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, membreId, dto, ct));

    [HttpDelete("membres/{membreId:guid}")]
    [Authorize(Policy = RolesApplication.PolitiquePeutGererEquipe)]
    public async Task<IActionResult> Retirer(Guid projetId, Guid membreId, CancellationToken ct)
    {
        await orchestrateur.RetirerAsync(projetId, membreId, ct);
        return NoContent();
    }

    [HttpPut("chef-projet")]
    [Authorize(Policy = RolesApplication.PolitiquePeutGererEquipe)]
    public async Task<ActionResult<MembreProjetDto>> DesignerChef(Guid projetId, DesignerChefProjetDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DesignerChefAsync(projetId, dto, ct));
}
