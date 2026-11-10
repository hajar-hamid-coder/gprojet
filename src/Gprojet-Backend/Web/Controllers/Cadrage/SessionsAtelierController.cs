using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Orchestration.Cadrage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Cadrage;

/// <summary>
/// Sessions d'atelier, post-its et votes d'un projet. Projet hors périmètre : 404 (PeutVoirProjet) ; observateur : 403 en écriture ;
/// clôture, minuteur et conversion réservés à l'animateur ou à un chef (403) ; session terminée : 409.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/cadrage/sessions")]
public sealed class SessionsAtelierController(AtelierOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SessionAtelierDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerSessionsAsync(projetId, ct));

    [HttpGet("{sessionId:guid}")]
    public async Task<ActionResult<SessionAtelierDto>> Obtenir(Guid projetId, Guid sessionId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirSessionAsync(projetId, sessionId, ct));

    [HttpPost]
    public async Task<ActionResult<SessionAtelierDto>> Creer(Guid projetId, SaisieSessionAtelierDto dto, CancellationToken ct)
    {
        var session = await orchestrateur.CreerSessionAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/cadrage/sessions/{session.Id}", session);
    }

    [HttpPost("{sessionId:guid}/ouverture")]
    public async Task<ActionResult<SessionAtelierDto>> Ouvrir(Guid projetId, Guid sessionId, CancellationToken ct) =>
        Ok(await orchestrateur.OuvrirAsync(projetId, sessionId, ct));

    [HttpPost("{sessionId:guid}/cloture")]
    public async Task<ActionResult<SessionAtelierDto>> Clore(Guid projetId, Guid sessionId, CancellationToken ct) =>
        Ok(await orchestrateur.CloreAsync(projetId, sessionId, ct));

    [HttpPost("{sessionId:guid}/minuteur")]
    public async Task<ActionResult<SessionAtelierDto>> DemarrerMinuteur(Guid projetId, Guid sessionId, DemarrerMinuteurDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DemarrerMinuteurAsync(projetId, sessionId, dto, ct));

    [HttpDelete("{sessionId:guid}/minuteur")]
    public async Task<ActionResult<SessionAtelierDto>> ArreterMinuteur(Guid projetId, Guid sessionId, CancellationToken ct) =>
        Ok(await orchestrateur.ArreterMinuteurAsync(projetId, sessionId, ct));

    [HttpGet("{sessionId:guid}/post-its")]
    public async Task<ActionResult<IReadOnlyList<PostItDto>>> ListerPostIts(Guid projetId, Guid sessionId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerPostItsAsync(projetId, sessionId, ct));

    [HttpPost("{sessionId:guid}/post-its")]
    public async Task<ActionResult<PostItDto>> AjouterPostIt(Guid projetId, Guid sessionId, SaisiePostItDto dto, CancellationToken ct)
    {
        var postIt = await orchestrateur.AjouterPostItAsync(projetId, sessionId, dto, ct);
        return Created($"/api/projets/{projetId}/cadrage/sessions/{sessionId}/post-its", postIt);
    }

    [HttpPut("{sessionId:guid}/post-its/{postItId:guid}")]
    public async Task<ActionResult<PostItDto>> ModifierPostIt(Guid projetId, Guid sessionId, Guid postItId, SaisiePostItDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierPostItAsync(projetId, sessionId, postItId, dto, ct));

    [HttpPut("{sessionId:guid}/post-its/{postItId:guid}/position")]
    public async Task<ActionResult<PostItDto>> DeplacerPostIt(Guid projetId, Guid sessionId, Guid postItId, DeplacerPostItDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DeplacerPostItAsync(projetId, sessionId, postItId, dto, ct));

    [HttpDelete("{sessionId:guid}/post-its/{postItId:guid}")]
    public async Task<IActionResult> SupprimerPostIt(Guid projetId, Guid sessionId, Guid postItId, CancellationToken ct)
    {
        await orchestrateur.SupprimerPostItAsync(projetId, sessionId, postItId, ct);
        return NoContent();
    }

    [HttpPost("{sessionId:guid}/post-its/{postItId:guid}/votes")]
    public async Task<ActionResult<PostItDto>> Voter(Guid projetId, Guid sessionId, Guid postItId, CancellationToken ct) =>
        Ok(await orchestrateur.VoterAsync(projetId, sessionId, postItId, ct));

    [HttpDelete("{sessionId:guid}/post-its/{postItId:guid}/votes")]
    public async Task<ActionResult<PostItDto>> RetirerVote(Guid projetId, Guid sessionId, Guid postItId, CancellationToken ct) =>
        Ok(await orchestrateur.RetirerVoteAsync(projetId, sessionId, postItId, ct));

    [HttpPost("{sessionId:guid}/post-its/{postItId:guid}/convertir-exigence")]
    public async Task<ActionResult<ExigenceDto>> ConvertirEnExigence(Guid projetId, Guid sessionId, Guid postItId, ConvertirEnExigenceDto dto, CancellationToken ct)
    {
        var exigence = await orchestrateur.ConvertirPostItEnExigenceAsync(projetId, sessionId, postItId, dto, ct);
        return Created($"/api/projets/{projetId}/exigences/{exigence.Id}", exigence);
    }
}
