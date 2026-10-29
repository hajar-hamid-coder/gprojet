using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>Tickets d'un projet et leurs liens. Projet hors périmètre : 404 (PeutVoirProjet) ; droit d'écriture contrôlé par le cas d'usage (403).</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/tickets")]
public sealed class TicketsController(TicketOrchestrator orchestrateur) : ControllerBase
{
    /// <summary>Tickets du projet, ou ceux d'une tâche avec <c>?tacheId=</c>.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TicketDto>>> Lister(Guid projetId, [FromQuery] Guid? tacheId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, tacheId, ct));

    [HttpGet("transitions-autorisees")]
    public async Task<ActionResult<IReadOnlyList<TransitionAutoriseeDto>>> ListerTransitionsAutorisees(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerTransitionsAutoriseesAsync(projetId, ct));

    [HttpPost]
    public async Task<ActionResult<TicketDto>> Creer(Guid projetId, SaisieTicketDto dto, CancellationToken ct)
    {
        var ticket = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/tickets", ticket);
    }

    [HttpPut("{ticketId:guid}")]
    public async Task<ActionResult<TicketDto>> Modifier(Guid projetId, Guid ticketId, SaisieTicketDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, ticketId, dto, ct));

    [HttpPut("{ticketId:guid}/rang")]
    public async Task<ActionResult<IReadOnlyList<TicketDto>>> Deplacer(Guid projetId, Guid ticketId, DeplacerTicketDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DeplacerAsync(projetId, ticketId, dto, ct));

    [HttpPost("{ticketId:guid}/transition")]
    public async Task<ActionResult<TicketDto>> Transiter(Guid projetId, Guid ticketId, TransiterTicketDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.TransiterAsync(projetId, ticketId, dto, ct));

    [HttpDelete("{ticketId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid ticketId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, ticketId, ct);
        return NoContent();
    }

    [HttpGet("{ticketId:guid}/liens")]
    public async Task<ActionResult<IReadOnlyList<LienTicketDto>>> ListerLiens(Guid projetId, Guid ticketId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerLiensAsync(projetId, ticketId, ct));

    [HttpPost("{ticketId:guid}/liens")]
    public async Task<ActionResult<LienTicketDto>> AjouterLien(Guid projetId, Guid ticketId, SaisieLienTicketDto dto, CancellationToken ct)
    {
        var lien = await orchestrateur.AjouterLienAsync(projetId, ticketId, dto, ct);
        return Created($"/api/projets/{projetId}/tickets/{ticketId}/liens", lien);
    }

    [HttpDelete("{ticketId:guid}/liens/{lienId:guid}")]
    public async Task<IActionResult> SupprimerLien(Guid projetId, Guid ticketId, Guid lienId, CancellationToken ct)
    {
        await orchestrateur.SupprimerLienAsync(projetId, ticketId, lienId, ct);
        return NoContent();
    }
}
