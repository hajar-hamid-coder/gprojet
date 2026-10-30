using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>Entités d'un modèle.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles/{modeleId:guid}/entites")]
public sealed class EntitesController(EntiteOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EntiteDto>>> Lister(Guid projetId, Guid modeleId, [FromQuery] Guid? moduleId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, modeleId, moduleId, ct));

    [HttpGet("{entiteId:guid}")]
    public async Task<ActionResult<EntiteDto>> Obtenir(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, modeleId, entiteId, ct));

    [HttpPost]
    public async Task<ActionResult<EntiteDto>> Creer(Guid projetId, Guid modeleId, SaisieEntiteDto dto, CancellationToken ct)
    {
        var entite = await orchestrateur.CreerAsync(projetId, modeleId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/entites/{entite.Id}", entite);
    }

    [HttpPut("{entiteId:guid}")]
    public async Task<ActionResult<EntiteDto>> Modifier(Guid projetId, Guid modeleId, Guid entiteId, SaisieEntiteDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, modeleId, entiteId, dto, ct));

    [HttpDelete("{entiteId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, modeleId, entiteId, ct);
        return NoContent();
    }
}
