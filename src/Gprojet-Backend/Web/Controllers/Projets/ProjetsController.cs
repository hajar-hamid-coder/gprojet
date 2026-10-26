using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Orchestration.Projets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Projets;

/// <summary>
/// Projets. Lecture et liste : périmètre courant (PeutVoirProjet, 404 hors périmètre) ; création : PeutCreerProjet (403),
/// l'entité au nom de laquelle on crée étant contrôlée par le cas d'usage.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets")]
public sealed class ProjetsController(ProjetOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageDto<ProjetResumeDto>>> Rechercher([FromQuery] ProjetRechercheDto recherche, CancellationToken ct) =>
        Ok(await orchestrateur.RechercherAsync(recherche, ct));

    [HttpGet("entites-creation")]
    [Authorize(Policy = RolesApplication.PolitiquePeutCreerProjet)]
    public async Task<ActionResult<IReadOnlyList<EntiteCreationDto>>> EntitesCreation(CancellationToken ct) =>
        Ok(await orchestrateur.ListerEntitesCreationAsync(ct));

    [HttpGet("a-affecter")]
    public async Task<ActionResult<FileAffectationDto>> AAffecter(CancellationToken ct) =>
        Ok(await orchestrateur.ListerFileAffectationAsync(ct));

    [HttpGet("{projetId:guid}")]
    public async Task<ActionResult<ProjetDto>> Obtenir(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, ct));

    [HttpGet("{projetId:guid}/historique")]
    public async Task<ActionResult<IReadOnlyList<HistoriqueProjetDto>>> Historique(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerHistoriqueAsync(projetId, ct));

    [HttpPost]
    [Authorize(Policy = RolesApplication.PolitiquePeutCreerProjet)]
    public async Task<ActionResult<ProjetDto>> Creer(CreerProjetDto dto, CancellationToken ct)
    {
        var cree = await orchestrateur.CreerAsync(dto, ct);
        return Created($"/api/projets/{cree.Id}", cree);
    }
}
