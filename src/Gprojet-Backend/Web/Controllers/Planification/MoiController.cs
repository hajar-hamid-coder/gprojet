using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>Travail de l'utilisateur courant, limité à son périmètre (tout utilisateur authentifié).</summary>
[ApiController]
[Route("api/moi")]
public sealed class MoiController(MoiOrchestrator orchestrateur) : ControllerBase
{
    /// <summary>La tâche prête la plus prioritaire ; 204 s'il n'y en a aucune.</summary>
    [HttpGet("prochaine-tache")]
    public async Task<ActionResult<MaTacheDto>> ProchaineTache(CancellationToken ct) =>
        await orchestrateur.ProchaineTacheAsync(ct) is { } t ? Ok(t) : NoContent();

    [HttpGet("tickets")]
    public async Task<ActionResult<IReadOnlyList<TicketDto>>> MesTickets(CancellationToken ct) =>
        Ok(await orchestrateur.MesTicketsAsync(ct));
}
