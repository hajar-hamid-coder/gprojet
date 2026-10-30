using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>Index d'une entité et leurs attributs.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles/{modeleId:guid}/entites/{entiteId:guid}/index")]
public sealed class IndexController(IndexOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IndexDto>>> Lister(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, modeleId, entiteId, ct));

    [HttpPost]
    public async Task<ActionResult<IndexDto>> Creer(Guid projetId, Guid modeleId, Guid entiteId, SaisieIndexDto dto, CancellationToken ct)
    {
        var index = await orchestrateur.CreerAsync(projetId, modeleId, entiteId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/entites/{entiteId}/index", index);
    }

    [HttpPut("{indexId:guid}")]
    public async Task<ActionResult<IndexDto>> Modifier(Guid projetId, Guid modeleId, Guid entiteId, Guid indexId, SaisieIndexDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, modeleId, entiteId, indexId, dto, ct));

    [HttpDelete("{indexId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid modeleId, Guid entiteId, Guid indexId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, modeleId, entiteId, indexId, ct);
        return NoContent();
    }

    [HttpPost("{indexId:guid}/attributs")]
    public async Task<ActionResult<IndexAttributDto>> AjouterAttribut(Guid projetId, Guid modeleId, Guid entiteId, Guid indexId, SaisieIndexAttributDto dto, CancellationToken ct)
    {
        var ligne = await orchestrateur.AjouterAttributAsync(projetId, modeleId, entiteId, indexId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/entites/{entiteId}/index", ligne);
    }

    [HttpPut("{indexId:guid}/attributs/{ligneId:guid}")]
    public async Task<ActionResult<IndexAttributDto>> ModifierAttribut(Guid projetId, Guid modeleId, Guid entiteId, Guid indexId, Guid ligneId, SaisieIndexAttributDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAttributAsync(projetId, modeleId, entiteId, indexId, ligneId, dto, ct));

    [HttpDelete("{indexId:guid}/attributs/{ligneId:guid}")]
    public async Task<IActionResult> SupprimerAttribut(Guid projetId, Guid modeleId, Guid entiteId, Guid indexId, Guid ligneId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAttributAsync(projetId, modeleId, entiteId, indexId, ligneId, ct);
        return NoContent();
    }
}
