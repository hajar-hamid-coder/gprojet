using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>Associations d'un modèle et leurs pattes.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles/{modeleId:guid}/associations")]
public sealed class AssociationsController(AssociationOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AssociationDto>>> Lister(Guid projetId, Guid modeleId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, modeleId, ct));

    [HttpGet("{associationId:guid}")]
    public async Task<ActionResult<AssociationDto>> Obtenir(Guid projetId, Guid modeleId, Guid associationId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, modeleId, associationId, ct));

    [HttpPost]
    public async Task<ActionResult<AssociationDto>> Creer(Guid projetId, Guid modeleId, SaisieAssociationDto dto, CancellationToken ct)
    {
        var association = await orchestrateur.CreerAsync(projetId, modeleId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/associations/{association.Id}", association);
    }

    [HttpPut("{associationId:guid}")]
    public async Task<ActionResult<AssociationDto>> Modifier(Guid projetId, Guid modeleId, Guid associationId, SaisieAssociationDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, modeleId, associationId, dto, ct));

    [HttpDelete("{associationId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid modeleId, Guid associationId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, modeleId, associationId, ct);
        return NoContent();
    }

    [HttpPost("{associationId:guid}/pattes")]
    public async Task<ActionResult<PatteDto>> AjouterPatte(Guid projetId, Guid modeleId, Guid associationId, SaisiePatteDto dto, CancellationToken ct)
    {
        var patte = await orchestrateur.AjouterPatteAsync(projetId, modeleId, associationId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/associations/{associationId}", patte);
    }

    [HttpPut("{associationId:guid}/pattes/{patteId:guid}")]
    public async Task<ActionResult<PatteDto>> ModifierPatte(Guid projetId, Guid modeleId, Guid associationId, Guid patteId, SaisiePatteDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierPatteAsync(projetId, modeleId, associationId, patteId, dto, ct));

    [HttpDelete("{associationId:guid}/pattes/{patteId:guid}")]
    public async Task<IActionResult> SupprimerPatte(Guid projetId, Guid modeleId, Guid associationId, Guid patteId, CancellationToken ct)
    {
        await orchestrateur.SupprimerPatteAsync(projetId, modeleId, associationId, patteId, ct);
        return NoContent();
    }
}
