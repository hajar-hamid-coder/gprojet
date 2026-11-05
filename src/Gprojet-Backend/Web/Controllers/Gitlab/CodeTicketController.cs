using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Backend.Orchestration.Gitlab;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Gitlab;

/// <summary>Vues GitLab d'un ticket (branches, commits, merge requests, pipeline) et création de sa branche. Projet hors périmètre : 404.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/tickets/{ticketId:guid}/gitlab")]
public sealed class CodeTicketController(CodeTicketOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CodeTicketDto>> Consulter(Guid projetId, Guid ticketId, CancellationToken ct) =>
        Ok(await orchestrateur.ConsulterAsync(projetId, ticketId, ct));

    [HttpPost("branche")]
    public async Task<ActionResult<BrancheGitlabDto>> CreerBranche(Guid projetId, Guid ticketId, CancellationToken ct)
    {
        var branche = await orchestrateur.CreerBrancheAsync(projetId, ticketId, ct);
        return Created($"/api/projets/{projetId}/tickets/{ticketId}/gitlab", branche);
    }
}
