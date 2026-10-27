using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>Workflows des tâches et tickets. Lecture : tout utilisateur authentifié ; écriture : les chefs (politique EstChef).</summary>
[ApiController]
[Route("api/planification/workflows")]
public sealed class WorkflowsController(WorkflowOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WorkflowDto>>> Lister(CancellationToken ct) => Ok(await orchestrateur.ListerAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkflowDto>> Obtenir(Guid id, CancellationToken ct) => Ok(await orchestrateur.ObtenirAsync(id, ct));

    [HttpPost]
    [Authorize(Policy = RolesApplication.PolitiqueEstChef)]
    public async Task<ActionResult<WorkflowDto>> Creer(CreerWorkflowDto dto, CancellationToken ct)
    {
        var cree = await orchestrateur.CreerAsync(dto, ct);
        return Created($"/api/planification/workflows/{cree.Id}", cree);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueEstChef)]
    public async Task<ActionResult<WorkflowDto>> Modifier(Guid id, ModifierWorkflowDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(id, dto, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueEstChef)]
    public async Task<IActionResult> Supprimer(Guid id, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/statuts")]
    [Authorize(Policy = RolesApplication.PolitiqueEstChef)]
    public async Task<ActionResult<WorkflowDto>> AjouterStatut(Guid id, SaisieStatutDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.AjouterStatutAsync(id, dto, ct));

    [HttpPut("{id:guid}/statuts/{statutId:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueEstChef)]
    public async Task<ActionResult<WorkflowDto>> ModifierStatut(Guid id, Guid statutId, SaisieStatutDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierStatutAsync(id, statutId, dto, ct));

    [HttpDelete("{id:guid}/statuts/{statutId:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueEstChef)]
    public async Task<ActionResult<WorkflowDto>> SupprimerStatut(Guid id, Guid statutId, CancellationToken ct) =>
        Ok(await orchestrateur.SupprimerStatutAsync(id, statutId, ct));

    [HttpPost("{id:guid}/transitions")]
    [Authorize(Policy = RolesApplication.PolitiqueEstChef)]
    public async Task<ActionResult<WorkflowDto>> AjouterTransition(Guid id, SaisieTransitionDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.AjouterTransitionAsync(id, dto, ct));

    [HttpPut("{id:guid}/transitions/{transitionId:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueEstChef)]
    public async Task<ActionResult<WorkflowDto>> ModifierTransition(Guid id, Guid transitionId, SaisieTransitionDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierTransitionAsync(id, transitionId, dto, ct));

    [HttpDelete("{id:guid}/transitions/{transitionId:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueEstChef)]
    public async Task<ActionResult<WorkflowDto>> SupprimerTransition(Guid id, Guid transitionId, CancellationToken ct) =>
        Ok(await orchestrateur.SupprimerTransitionAsync(id, transitionId, ct));
}
