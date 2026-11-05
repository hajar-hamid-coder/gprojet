using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Backend.Orchestration.Gitlab;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Gitlab;

/// <summary>Releases, notes de version et milestones de phase du dépôt GitLab lié au projet. Projet hors périmètre : 404.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/gitlab")]
public sealed class ReleaseGitlabController(ReleaseGitlabOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("releases/notes")]
    public async Task<ActionResult<NotesVersionDto>> Notes(Guid projetId, [FromQuery] string de, [FromQuery] string vers, CancellationToken ct) =>
        Ok(await orchestrateur.NotesAsync(projetId, vers, de, ct));

    [HttpPost("releases")]
    public async Task<ActionResult<ReleaseGitlabDto>> Publier(Guid projetId, CreerReleaseDto dto, CancellationToken ct)
    {
        var release = await orchestrateur.PublierAsync(projetId, dto, ct);
        return Created(release.Url, release);
    }

    [HttpPost("phases/{phaseId:guid}/milestone")]
    public async Task<ActionResult<MilestonePhaseDto>> Milestone(Guid projetId, Guid phaseId, CancellationToken ct) =>
        Ok(await orchestrateur.MilestoneAsync(projetId, phaseId, ct));
}
