using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Orchestration.Projets;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Projets;

/// <summary>
/// Projets. Création : chefs et délégataires portant le droit de création (contrôlé par le cas d'usage, 403 sinon) ;
/// lecture : périmètre courant (404 hors périmètre).
/// </summary>
[ApiController]
[Route("api/projets")]
public sealed class ProjetsController(ProjetOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjetDto>> Obtenir(Guid id, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<ProjetDto>> Creer(CreerProjetDto dto, CancellationToken ct)
    {
        var cree = await orchestrateur.CreerAsync(dto, ct);
        return Created($"/api/projets/{cree.Id}", cree);
    }
}
