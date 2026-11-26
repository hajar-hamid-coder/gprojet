using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Wiki;
using Gprojet.Backend.Orchestration.Wiki;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Wiki;

/// <summary>Wiki d'un projet : pages Markdown en arborescence, versions, comparaison, restauration et modèles. Projet hors périmètre : 404 ; observateur : 403 en écriture.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/wiki")]
public sealed class WikiController(WikiOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("modeles")]
    public ActionResult<IReadOnlyList<ModeleWikiDto>> ListerModeles(Guid projetId) => Ok(orchestrateur.ListerModeles());

    [HttpGet("pages")]
    public async Task<ActionResult<IReadOnlyList<PageWikiResumeDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpGet("pages/{pageId:guid}")]
    public async Task<ActionResult<PageWikiDto>> Obtenir(Guid projetId, Guid pageId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, pageId, ct));

    [HttpPost("pages")]
    public async Task<ActionResult<PageWikiDto>> Creer(Guid projetId, SaisiePageWikiDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.CreerAsync(projetId, dto, ct));

    [HttpPut("pages/{pageId:guid}")]
    public async Task<ActionResult<PageWikiDto>> Modifier(Guid projetId, Guid pageId, SaisiePageWikiDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, pageId, dto, ct));

    [HttpDelete("pages/{pageId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid pageId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, pageId, ct);
        return NoContent();
    }

    [HttpGet("pages/{pageId:guid}/versions")]
    public async Task<ActionResult<IReadOnlyList<VersionPageWikiDto>>> ListerVersions(Guid projetId, Guid pageId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerVersionsAsync(projetId, pageId, ct));

    [HttpGet("pages/{pageId:guid}/versions/{numero:int}")]
    public async Task<ActionResult<VersionPageWikiDto>> ObtenirVersion(Guid projetId, Guid pageId, int numero, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirVersionAsync(projetId, pageId, numero, ct));

    [HttpGet("pages/{pageId:guid}/comparaison")]
    public async Task<ActionResult<ComparaisonWikiDto>> Comparer(Guid projetId, Guid pageId, [FromQuery] int de, [FromQuery] int vers, CancellationToken ct) =>
        Ok(await orchestrateur.ComparerAsync(projetId, pageId, de, vers, ct));

    [HttpPost("pages/{pageId:guid}/versions/{numero:int}/restauration")]
    public async Task<ActionResult<PageWikiDto>> Restaurer(Guid projetId, Guid pageId, int numero, CancellationToken ct) =>
        Ok(await orchestrateur.RestaurerAsync(projetId, pageId, numero, ct));
}
