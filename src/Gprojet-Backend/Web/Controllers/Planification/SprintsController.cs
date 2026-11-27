using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>
/// Mode Scrum d'un projet : sprints, équipe et capacité, backlog, planning poker, rétrospective, burndown / burnup / flux cumulé et vélocité.
/// Projet hors périmètre : 404 ; observateur : 403 en écriture.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/sprints")]
public sealed class SprintsController(SprintOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SprintDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpGet("velocite")]
    public async Task<ActionResult<VelociteDto>> Velocite(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.VelociteAsync(projetId, ct));

    [HttpGet("{sprintId:guid}")]
    public async Task<ActionResult<SprintDetailDto>> Obtenir(Guid projetId, Guid sprintId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, sprintId, ct));

    [HttpPost]
    public async Task<ActionResult<SprintDto>> Creer(Guid projetId, SaisieSprintDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.CreerAsync(projetId, dto, ct));

    [HttpPut("{sprintId:guid}")]
    public async Task<ActionResult<SprintDto>> Modifier(Guid projetId, Guid sprintId, SaisieSprintDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, sprintId, dto, ct));

    [HttpDelete("{sprintId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid sprintId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, sprintId, ct);
        return NoContent();
    }

    [HttpPut("{sprintId:guid}/membres")]
    public async Task<ActionResult<SprintDetailDto>> DefinirMembres(Guid projetId, Guid sprintId, SaisieMembresSprintDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DefinirMembresAsync(projetId, sprintId, dto, ct));

    [HttpPost("{sprintId:guid}/tickets")]
    public async Task<ActionResult<SprintDetailDto>> AjouterTicket(Guid projetId, Guid sprintId, SaisieSprintTicketDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.AjouterTicketAsync(projetId, sprintId, dto, ct));

    [HttpDelete("{sprintId:guid}/tickets/{ticketId:guid}")]
    public async Task<ActionResult<SprintDetailDto>> RetirerTicket(Guid projetId, Guid sprintId, Guid ticketId, CancellationToken ct) =>
        Ok(await orchestrateur.RetirerTicketAsync(projetId, sprintId, ticketId, ct));

    [HttpPost("{sprintId:guid}/demarrage")]
    public async Task<ActionResult<SprintDetailDto>> Demarrer(Guid projetId, Guid sprintId, CancellationToken ct) =>
        Ok(await orchestrateur.DemarrerAsync(projetId, sprintId, ct));

    [HttpPost("{sprintId:guid}/cloture")]
    public async Task<ActionResult<SprintDetailDto>> Cloturer(Guid projetId, Guid sprintId, CancellationToken ct) =>
        Ok(await orchestrateur.CloturerAsync(projetId, sprintId, ct));

    [HttpGet("{sprintId:guid}/suivi")]
    public async Task<ActionResult<SuiviSprintDto>> Suivre(Guid projetId, Guid sprintId, CancellationToken ct) =>
        Ok(await orchestrateur.SuivreAsync(projetId, sprintId, ct));

    [HttpGet("{sprintId:guid}/tickets/{ticketId:guid}/poker")]
    public async Task<ActionResult<PokerDto>> Poker(Guid projetId, Guid sprintId, Guid ticketId, CancellationToken ct) =>
        Ok(await orchestrateur.PokerAsync(projetId, sprintId, ticketId, ct));

    [HttpPut("{sprintId:guid}/tickets/{ticketId:guid}/poker/vote")]
    public async Task<ActionResult<PokerDto>> Voter(Guid projetId, Guid sprintId, Guid ticketId, SaisieVotePokerDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.VoterAsync(projetId, sprintId, ticketId, dto, ct));

    [HttpPost("{sprintId:guid}/tickets/{ticketId:guid}/poker/revelation")]
    public async Task<ActionResult<PokerDto>> Reveler(Guid projetId, Guid sprintId, Guid ticketId, CancellationToken ct) =>
        Ok(await orchestrateur.RevelerAsync(projetId, sprintId, ticketId, ct));

    [HttpPost("{sprintId:guid}/tickets/{ticketId:guid}/poker/nouveau-tour")]
    public async Task<ActionResult<PokerDto>> NouveauTour(Guid projetId, Guid sprintId, Guid ticketId, CancellationToken ct) =>
        Ok(await orchestrateur.NouveauTourAsync(projetId, sprintId, ticketId, ct));

    [HttpPut("{sprintId:guid}/tickets/{ticketId:guid}/poker/points")]
    public async Task<ActionResult<PokerDto>> ValiderPoints(Guid projetId, Guid sprintId, Guid ticketId, SaisieVotePokerDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ValiderPointsAsync(projetId, sprintId, ticketId, dto, ct));

    [HttpGet("{sprintId:guid}/retrospective")]
    public async Task<ActionResult<IReadOnlyList<PointRetrospectiveDto>>> ListerPoints(Guid projetId, Guid sprintId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerPointsAsync(projetId, sprintId, ct));

    [HttpPost("{sprintId:guid}/retrospective")]
    public async Task<ActionResult<PointRetrospectiveDto>> AjouterPoint(Guid projetId, Guid sprintId, SaisiePointRetrospectiveDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.AjouterPointAsync(projetId, sprintId, dto, ct));

    [HttpDelete("{sprintId:guid}/retrospective/{pointId:guid}")]
    public async Task<IActionResult> SupprimerPoint(Guid projetId, Guid sprintId, Guid pointId, CancellationToken ct)
    {
        await orchestrateur.SupprimerPointAsync(projetId, sprintId, pointId, ct);
        return NoContent();
    }

    [HttpPost("{sprintId:guid}/retrospective/{pointId:guid}/ticket")]
    public async Task<ActionResult<PointRetrospectiveDto>> ActionVersTicket(Guid projetId, Guid sprintId, Guid pointId, ActionVersTicketDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ActionVersTicketAsync(projetId, sprintId, pointId, dto, ct));
}
