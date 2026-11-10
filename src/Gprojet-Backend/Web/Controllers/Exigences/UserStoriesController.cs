using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Orchestration.Exigences;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Exigences;

/// <summary>User stories d'un projet et critères d'acceptation Gherkin. Projet hors périmètre : 404 ; observateur : 403 ; exigence d'un autre projet : 422 ; critère mal formé : 400.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/user-stories")]
public sealed class UserStoriesController(UserStoryOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserStoryDto>>> Lister(Guid projetId, [FromQuery] Guid? exigenceId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, exigenceId, ct));

    [HttpGet("{storyId:guid}")]
    public async Task<ActionResult<UserStoryDto>> Obtenir(Guid projetId, Guid storyId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, storyId, ct));

    [HttpPost]
    public async Task<ActionResult<UserStoryDto>> Creer(Guid projetId, SaisieUserStoryDto dto, CancellationToken ct)
    {
        var story = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/user-stories/{story.Id}", story);
    }

    [HttpPut("{storyId:guid}")]
    public async Task<ActionResult<UserStoryDto>> Modifier(Guid projetId, Guid storyId, SaisieUserStoryDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, storyId, dto, ct));

    [HttpDelete("{storyId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid storyId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, storyId, ct);
        return NoContent();
    }

    /// <summary>Ajoute un critère ; renvoie la story à jour.</summary>
    [HttpPost("{storyId:guid}/criteres")]
    public async Task<ActionResult<UserStoryDto>> AjouterCritere(Guid projetId, Guid storyId, SaisieCritereAcceptationDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.AjouterCritereAsync(projetId, storyId, dto, ct));

    [HttpPut("{storyId:guid}/criteres/{critereId:guid}")]
    public async Task<ActionResult<UserStoryDto>> ModifierCritere(Guid projetId, Guid storyId, Guid critereId, SaisieCritereAcceptationDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierCritereAsync(projetId, storyId, critereId, dto, ct));

    [HttpDelete("{storyId:guid}/criteres/{critereId:guid}")]
    public async Task<ActionResult<UserStoryDto>> SupprimerCritere(Guid projetId, Guid storyId, Guid critereId, CancellationToken ct) =>
        Ok(await orchestrateur.SupprimerCritereAsync(projetId, storyId, critereId, ct));
}
