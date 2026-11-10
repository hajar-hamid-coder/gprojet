using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Orchestration.Cadrage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Cadrage;

/// <summary>Idées de cadrage d'un projet. Projet hors périmètre : 404 (PeutVoirProjet) ; droit d'écriture contrôlé par le cas d'usage (observateur : 403).</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/cadrage/idees")]
public sealed class IdeesController(IdeeOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IdeeDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    /// <summary>Classement par score. <c>methode</c> : <c>rice</c> (défaut) ou <c>valeur_effort</c> (autre valeur : 400).</summary>
    [HttpGet("classement")]
    public async Task<ActionResult<IReadOnlyList<ClassementIdeeDto>>> Classer(Guid projetId, [FromQuery] string? methode, CancellationToken ct) =>
        Ok(await orchestrateur.ClasserAsync(projetId, methode, ct));

    [HttpPut("{ideeId:guid}/scoring")]
    public async Task<ActionResult<IdeeDto>> Noter(Guid projetId, Guid ideeId, SaisieScoringIdeeDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.NoterAsync(projetId, ideeId, dto, ct));

    [HttpPost]
    public async Task<ActionResult<IdeeDto>> Creer(Guid projetId, SaisieIdeeDto dto, CancellationToken ct)
    {
        var idee = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/cadrage/idees", idee);
    }

    [HttpPut("{ideeId:guid}")]
    public async Task<ActionResult<IdeeDto>> Modifier(Guid projetId, Guid ideeId, SaisieIdeeDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, ideeId, dto, ct));

    [HttpDelete("{ideeId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid ideeId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, ideeId, ct);
        return NoContent();
    }

    [HttpPost("{ideeId:guid}/convertir-exigence")]
    public async Task<ActionResult<ExigenceDto>> ConvertirEnExigence(Guid projetId, Guid ideeId, ConvertirEnExigenceDto dto, CancellationToken ct)
    {
        var exigence = await orchestrateur.ConvertirEnExigenceAsync(projetId, ideeId, dto, ct);
        return Created($"/api/projets/{projetId}/exigences/{exigence.Id}", exigence);
    }
}
