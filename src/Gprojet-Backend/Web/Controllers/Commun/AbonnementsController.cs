using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Commun;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Commun;

/// <summary>Éléments suivis par l'agent courant. S'abonner à un élément hors périmètre ou inexistant : 404 (jamais 403) ; PUT et DELETE sont idempotents.</summary>
[ApiController]
[Route("api/abonnements")]
public sealed class AbonnementsController(AbonnementOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AbonnementDto>>> Lister(CancellationToken ct) => Ok(await orchestrateur.ListerAsync(ct));

    [HttpPut("{typeCible}/{cibleId:guid}")]
    public async Task<IActionResult> Abonner(TypeDeCibleCommentaire typeCible, Guid cibleId, CancellationToken ct)
    {
        await orchestrateur.AbonnerAsync(typeCible, cibleId, ct);
        return NoContent();
    }

    [HttpDelete("{typeCible}/{cibleId:guid}")]
    public async Task<IActionResult> Desabonner(TypeDeCibleCommentaire typeCible, Guid cibleId, CancellationToken ct)
    {
        await orchestrateur.DesabonnerAsync(typeCible, cibleId, ct);
        return NoContent();
    }
}
