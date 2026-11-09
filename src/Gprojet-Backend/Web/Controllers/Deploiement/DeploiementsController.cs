using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Backend.Orchestration.Deploiement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Deploiement;

/// <summary>
/// Déploiements d'un projet : déclenchement (écriture projet, PROD réservé aux chefs) et historique paginé. Projet hors périmètre : 404 (PeutVoirProjet) ;
/// échec GitLab : 502 (l'exécution reste visible en ECHEC) ; déjà un déploiement en cours sur l'environnement : 409.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/deploiements")]
public sealed class DeploiementsController(DeploiementOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageDto<DeploiementDto>>> Lister(
        Guid projetId, [FromQuery] Guid? environnementId, [FromQuery] int page = 1, [FromQuery] int taille = PageRequete.TailleParDefaut, CancellationToken ct = default) =>
        Ok(await orchestrateur.ListerAsync(projetId, environnementId, new PageRequete { Page = page, Taille = taille }, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DeploiementDto>> Obtenir(Guid projetId, Guid id, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, id, ct));

    [HttpPost]
    public async Task<ActionResult<DeploiementDto>> Declencher(Guid projetId, DeclencherDeploiementDto dto, CancellationToken ct)
    {
        var deploiement = await orchestrateur.DeclencherAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/deploiements/{deploiement.Id}", deploiement);
    }
}
