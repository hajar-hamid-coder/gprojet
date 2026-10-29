using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Orchestration.Temps;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Temps;

/// <summary>Paramètres du temps. Lecture : tout utilisateur authentifié ; écriture : politique Administration.</summary>
[ApiController]
[Route("api/temps/parametres")]
public sealed class ParametresTempsController(ParametresTempsOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ParametresTempsDto>> Lire(CancellationToken ct) =>
        Ok(await orchestrateur.LireAsync(ct));

    [HttpPut]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<ParametresTempsDto>> Modifier(ParametresTempsDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(dto, ct));
}
