using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>Attributs d'une entité ou d'une association : le propriétaire est celui de la route.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles/{modeleId:guid}")]
public sealed class AttributsController(AttributOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("entites/{entiteId:guid}/attributs")]
    public async Task<ActionResult<IReadOnlyList<AttributDto>>> ListerDeEntite(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerDeEntiteAsync(projetId, modeleId, entiteId, ct));

    [HttpPost("entites/{entiteId:guid}/attributs")]
    public async Task<ActionResult<AttributDto>> CreerPourEntite(Guid projetId, Guid modeleId, Guid entiteId, SaisieAttributDto dto, CancellationToken ct)
    {
        var attribut = await orchestrateur.CreerPourEntiteAsync(projetId, modeleId, entiteId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/entites/{entiteId}/attributs", attribut);
    }

    [HttpPut("entites/{entiteId:guid}/attributs/{attributId:guid}")]
    public async Task<ActionResult<AttributDto>> ModifierDeEntite(Guid projetId, Guid modeleId, Guid entiteId, Guid attributId, SaisieAttributDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierDeEntiteAsync(projetId, modeleId, entiteId, attributId, dto, ct));

    [HttpDelete("entites/{entiteId:guid}/attributs/{attributId:guid}")]
    public async Task<IActionResult> SupprimerDeEntite(Guid projetId, Guid modeleId, Guid entiteId, Guid attributId, CancellationToken ct)
    {
        await orchestrateur.SupprimerDeEntiteAsync(projetId, modeleId, entiteId, attributId, ct);
        return NoContent();
    }

    [HttpGet("associations/{associationId:guid}/attributs")]
    public async Task<ActionResult<IReadOnlyList<AttributDto>>> ListerDeAssociation(Guid projetId, Guid modeleId, Guid associationId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerDeAssociationAsync(projetId, modeleId, associationId, ct));

    [HttpPost("associations/{associationId:guid}/attributs")]
    public async Task<ActionResult<AttributDto>> CreerPourAssociation(Guid projetId, Guid modeleId, Guid associationId, SaisieAttributDto dto, CancellationToken ct)
    {
        var attribut = await orchestrateur.CreerPourAssociationAsync(projetId, modeleId, associationId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/associations/{associationId}/attributs", attribut);
    }

    [HttpPut("associations/{associationId:guid}/attributs/{attributId:guid}")]
    public async Task<ActionResult<AttributDto>> ModifierDeAssociation(Guid projetId, Guid modeleId, Guid associationId, Guid attributId, SaisieAttributDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierDeAssociationAsync(projetId, modeleId, associationId, attributId, dto, ct));

    [HttpDelete("associations/{associationId:guid}/attributs/{attributId:guid}")]
    public async Task<IActionResult> SupprimerDeAssociation(Guid projetId, Guid modeleId, Guid associationId, Guid attributId, CancellationToken ct)
    {
        await orchestrateur.SupprimerDeAssociationAsync(projetId, modeleId, associationId, attributId, ct);
        return NoContent();
    }
}
