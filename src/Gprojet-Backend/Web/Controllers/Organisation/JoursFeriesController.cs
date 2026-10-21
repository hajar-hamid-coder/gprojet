using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Orchestration.Organisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Organisation;

/// <summary>Jours fériés (dates concrètes, y compris les fêtes mobiles). Lecture : tout authentifié ; écriture : politique Administration.</summary>
[ApiController]
[Route("api/organisation/jours-feries")]
public sealed class JoursFeriesController(JourFerieOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<JourFerieDto>>> Lister([FromQuery] int? annee, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(annee, ct));

    [HttpPost]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<JourFerieDto>> Definir(DefinirJourFerieDto dto, CancellationToken ct)
    {
        var cree = await orchestrateur.DefinirAsync(dto, ct);
        return Created($"/api/organisation/jours-feries/{cree.Id}", cree);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<IActionResult> Supprimer(Guid id, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(id, ct);
        return NoContent();
    }
}
