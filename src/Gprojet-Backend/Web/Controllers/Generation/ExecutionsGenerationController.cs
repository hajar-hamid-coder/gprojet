using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Orchestration.Generation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Generation;

/// <summary>Historique des générations du projet (version du modèle, fichiers, statut, durée, déclencheur), paginé ; projet hors périmètre : 404.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/generation/executions")]
public sealed class ExecutionsGenerationController(HistoriqueGenerationOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageDto<ExecutionGenerationDto>>> Lister(
        Guid projetId, [FromQuery] Guid? modeleId, [FromQuery] int page = 1, [FromQuery] int taille = PageRequete.TailleParDefaut, CancellationToken ct = default) =>
        Ok(await orchestrateur.ListerAsync(projetId, modeleId, new PageRequete { Page = page, Taille = taille }, ct));
}
