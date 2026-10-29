using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Orchestration.Temps;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Temps;

/// <summary>Chronomètre de l'agent courant (un seul actif). Tout utilisateur authentifié.</summary>
[ApiController]
[Route("api/temps/chronometre")]
public sealed class ChronometreController(ChronometreOrchestrator orchestrateur) : ControllerBase
{
    /// <summary>Chronomètre actif, ou 204 s'il n'y en a pas.</summary>
    [HttpGet]
    public async Task<ActionResult<ChronometreDto>> Obtenir(CancellationToken ct) =>
        await orchestrateur.ObtenirActifAsync(ct) is { } actif ? Ok(actif) : NoContent();

    /// <summary>Démarre depuis un ticket ; arrête d'abord (avec saisie) un chronomètre déjà actif.</summary>
    [HttpPost]
    public async Task<ActionResult<ChronometreDto>> Demarrer(DemarrerChronometreDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DemarrerAsync(dto, ct));

    /// <summary>Arrête le chronomètre et renvoie la saisie CHRONO créée ; 404 s'il n'y en a pas.</summary>
    [HttpPost("arreter")]
    public async Task<ActionResult<SaisieTempsDto>> Arreter(CancellationToken ct) => Ok(await orchestrateur.ArreterAsync(ct));
}
