using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Orchestration.Projets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Projets;

/// <summary>Types de projet et modèles de phases. Lecture : tout utilisateur authentifié ; écriture : politique Administration.</summary>
[ApiController]
[Route("api/projets/types-projet")]
public sealed class TypesProjetController(TypeProjetOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TypeProjetDto>>> Lister(CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TypeProjetDto>> Obtenir(Guid id, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(id, ct));

    [HttpPost]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<TypeProjetDto>> Creer(CreerTypeProjetDto dto, CancellationToken ct)
    {
        var cree = await orchestrateur.CreerAsync(dto, ct);
        return Created($"/api/projets/types-projet/{cree.Id}", cree);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<TypeProjetDto>> Modifier(Guid id, ModifierTypeProjetDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(id, dto, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<IActionResult> Supprimer(Guid id, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(id, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/modeles-phases")]
    public async Task<ActionResult<IReadOnlyList<ModelePhaseDto>>> ListerModeles(Guid id, CancellationToken ct) =>
        Ok(await orchestrateur.ListerModelesAsync(id, ct));

    [HttpPost("{id:guid}/modeles-phases")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<ModelePhaseDto>> AjouterModele(Guid id, DefinirModelePhaseDto dto, CancellationToken ct)
    {
        var cree = await orchestrateur.AjouterModeleAsync(id, dto, ct);
        return Created($"/api/projets/types-projet/{id}/modeles-phases/{cree.Id}", cree);
    }

    [HttpPut("{id:guid}/modeles-phases/ordre")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<IReadOnlyList<ModelePhaseDto>>> Reordonner(Guid id, ReordonnerModelesPhasesDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ReordonnerAsync(id, dto, ct));

    [HttpPut("{id:guid}/modeles-phases/{modeleId:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<ModelePhaseDto>> ModifierModele(Guid id, Guid modeleId, DefinirModelePhaseDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierModeleAsync(id, modeleId, dto, ct));

    [HttpDelete("{id:guid}/modeles-phases/{modeleId:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<IActionResult> SupprimerModele(Guid id, Guid modeleId, CancellationToken ct)
    {
        await orchestrateur.SupprimerModeleAsync(id, modeleId, ct);
        return NoContent();
    }
}
