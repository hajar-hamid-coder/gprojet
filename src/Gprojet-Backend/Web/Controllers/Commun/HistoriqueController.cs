using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Commun;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Commun;

/// <summary>Frise d'historique d'un élément (hors périmètre ou inexistant : 404) et vérification de la chaîne d'empreintes (administration).</summary>
[ApiController]
[Route("api/historique")]
public sealed class HistoriqueController(HistoriqueOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("{typeCible}/{cibleId:guid}")]
    public async Task<ActionResult<IReadOnlyList<HistoriqueDto>>> Frise(TypeDeCibleCommentaire typeCible, Guid cibleId, CancellationToken ct) =>
        Ok(await orchestrateur.FriseAsync(typeCible, cibleId, ct));

    [HttpGet("verification")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<VerificationChaineDto>> Verifier(CancellationToken ct) => Ok(await orchestrateur.VerifierChaineAsync(ct));
}
