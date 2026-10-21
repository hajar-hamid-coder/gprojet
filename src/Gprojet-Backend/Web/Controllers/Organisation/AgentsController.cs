using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Orchestration.Organisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Organisation;

/// <summary>Agents. Lecture : tout utilisateur authentifié (limitée à son périmètre, plus sa propre fiche) ; écriture : politique Administration.</summary>
[ApiController]
[Route("api/organisation/agents")]
public sealed class AgentsController(AgentOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageDto<AgentDto>>> Rechercher([FromQuery] AgentRechercheDto recherche, CancellationToken ct) =>
        await orchestrateur.RechercherAsync(recherche, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AgentDto>> Obtenir(Guid id, CancellationToken ct) =>
        await orchestrateur.ObtenirAsync(id, ct);

    [HttpGet("{id:guid}/rattachements")]
    public async Task<ActionResult<IReadOnlyList<RattachementDto>>> ListerRattachements(Guid id, CancellationToken ct) =>
        Ok(await orchestrateur.ListerRattachementsAsync(id, ct));

    [HttpPost]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<AgentDto>> Creer(CreerAgentDto dto, CancellationToken ct)
    {
        var cree = await orchestrateur.CreerAsync(dto, ct);
        return CreatedAtAction(nameof(Obtenir), new { id = cree.Id }, cree);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<AgentDto>> Modifier(Guid id, ModifierAgentDto dto, CancellationToken ct) =>
        await orchestrateur.ModifierAsync(id, dto, ct);

    [HttpPost("{id:guid}/muter")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<AgentDto>> Muter(Guid id, MuterAgentDto dto, CancellationToken ct) =>
        await orchestrateur.MuterAsync(id, dto, ct);

    [HttpPut("{id:guid}/competences/{competenceId:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<AgentDto>> DefinirCompetence(Guid id, Guid competenceId, DefinirCompetenceDto dto, CancellationToken ct) =>
        await orchestrateur.DefinirCompetenceAsync(id, competenceId, dto, ct);

    [HttpDelete("{id:guid}/competences/{competenceId:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<AgentDto>> RetirerCompetence(Guid id, Guid competenceId, CancellationToken ct) =>
        await orchestrateur.RetirerCompetenceAsync(id, competenceId, ct);
}
