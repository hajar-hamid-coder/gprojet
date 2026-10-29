using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Orchestration.Temps;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Temps;

/// <summary>Synthèse prévu / consommé / reste à faire d'un projet. Projet hors périmètre : 404 (PeutVoirProjet).</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/temps/synthese")]
public sealed class SyntheseTempsController(SyntheseTempsOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SyntheseTempsDto>> Lire(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.LireAsync(projetId, ct));
}
