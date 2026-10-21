using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Orchestration.Organisation;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Organisation;

/// <summary>Délégations données ou reçues par l'utilisateur ; seul le responsable de l'entité délègue (403 sinon).</summary>
[ApiController]
[Route("api/organisation/delegations")]
public sealed class DelegationsController(DelegationOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DelegationDto>>> Lister(CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(ct));

    [HttpPost]
    public async Task<ActionResult<DelegationDto>> Creer(CreerDelegationDto dto, CancellationToken ct)
    {
        var creee = await orchestrateur.CreerAsync(dto, ct);
        return Created($"/api/organisation/delegations/{creee.Id}", creee);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Revoquer(Guid id, CancellationToken ct)
    {
        await orchestrateur.RevoquerAsync(id, ct);
        return NoContent();
    }
}
