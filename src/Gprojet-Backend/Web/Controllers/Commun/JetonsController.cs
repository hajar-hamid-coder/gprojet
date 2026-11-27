using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Commun;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Commun;

/// <summary>
/// Jetons d'accès personnels de l'agent courant (API publique). Réservé à la session de l'agent : un jeton ne peut ni en créer ni en révoquer (403).
/// La valeur n'est renvoyée qu'à la création (201) ; révoquer un jeton d'autrui : 404 ; un jeton révoqué répond 401 sur l'API.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiqueSansJeton)]
[Route("api/jetons")]
public sealed class JetonsController(JetonOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<JetonDto>>> Lister(CancellationToken ct) => Ok(await orchestrateur.ListerAsync(ct));

    [HttpPost]
    public async Task<ActionResult<JetonCreeDto>> Creer(SaisieJetonDto dto, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await orchestrateur.CreerAsync(dto, ct));

    [HttpDelete("{jetonId:guid}")]
    public async Task<IActionResult> Revoquer(Guid jetonId, CancellationToken ct)
    {
        await orchestrateur.RevoquerAsync(jetonId, ct);
        return NoContent();
    }
}
