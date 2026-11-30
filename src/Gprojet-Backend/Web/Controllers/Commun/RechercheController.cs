using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Commun;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Commun;

/// <summary>Recherche globale (palette de commandes) dans le périmètre de l'agent authentifié.</summary>
[ApiController]
[Route("api/recherche")]
public sealed class RechercheController(RechercheOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ResultatRechercheDto>>> Rechercher([FromQuery] string? q, [FromQuery] int limite = 10, CancellationToken ct = default) =>
        Ok(await orchestrateur.RechercherAsync(q, limite, ct));
}
