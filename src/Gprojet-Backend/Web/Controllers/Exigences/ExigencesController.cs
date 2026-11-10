using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Orchestration.Exigences;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Exigences;

/// <summary>
/// Exigences d'un projet (numérotées EXG-nnn). Projet hors périmètre : 404 (PeutVoirProjet) ; droit d'écriture contrôlé par le cas d'usage (observateur : 403) ;
/// exigence validée, obsolète ou ancienne version : 409 à la modification (elle évolue par demande de changement).
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/exigences")]
public sealed class ExigencesController(ExigenceOrchestrator orchestrateur) : ControllerBase
{
    /// <summary>Exigences courantes, filtrables (type, statut, priorité, titre) et paginées.</summary>
    [HttpGet]
    public async Task<ActionResult<PageDto<ExigenceDto>>> Lister(
        Guid projetId, [FromQuery] TypeDeExigence? type, [FromQuery] StatutDeExigence? statut, [FromQuery] PrioriteDeExigence? priorite, [FromQuery] string? q,
        [FromQuery] int page = 1, [FromQuery] int taille = PageRequete.TailleParDefaut, CancellationToken ct = default) =>
        Ok(await orchestrateur.ListerAsync(projetId, type, statut, priorite, q, new PageRequete { Page = page, Taille = taille }, ct));

    [HttpGet("{exigenceId:guid}")]
    public async Task<ActionResult<ExigenceDto>> Obtenir(Guid projetId, Guid exigenceId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, exigenceId, ct));

    /// <summary>Historique : toutes les versions du numéro, de la plus récente à la plus ancienne.</summary>
    [HttpGet("{exigenceId:guid}/versions")]
    public async Task<ActionResult<IReadOnlyList<ExigenceDto>>> Versions(Guid projetId, Guid exigenceId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerVersionsAsync(projetId, exigenceId, ct));

    [HttpPost]
    public async Task<ActionResult<ExigenceDto>> Creer(Guid projetId, SaisieExigenceDto dto, CancellationToken ct)
    {
        var exigence = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/exigences/{exigence.Id}", exigence);
    }

    [HttpPut("{exigenceId:guid}")]
    public async Task<ActionResult<ExigenceDto>> Modifier(Guid projetId, Guid exigenceId, SaisieExigenceDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, exigenceId, dto, ct));

    /// <summary>Changement de statut : transition invalide 409 ; Validée et Rejetée réservées aux chefs (403).</summary>
    [HttpPut("{exigenceId:guid}/statut")]
    public async Task<ActionResult<ExigenceDto>> ChangerStatut(Guid projetId, Guid exigenceId, ChangerStatutExigenceDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ChangerStatutAsync(projetId, exigenceId, dto, ct));

    [HttpDelete("{exigenceId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid exigenceId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, exigenceId, ct);
        return NoContent();
    }
}
