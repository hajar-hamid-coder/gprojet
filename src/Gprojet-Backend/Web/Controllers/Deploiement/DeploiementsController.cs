using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Backend.Orchestration.Deploiement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Deploiement;

/// <summary>
/// Déploiements d'un projet : déclenchement (écriture projet, PROD réservé aux chefs et soumis à l'approbation d'un autre chef), rollback et historique paginé. Projet hors périmètre : 404 (PeutVoirProjet) ;
/// échec GitLab : 502 (l'exécution reste visible en ECHEC) ; déjà un déploiement en cours sur l'environnement : 409.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/deploiements")]
public sealed class DeploiementsController(DeploiementOrchestrator orchestrateur, IndicateursDoraOrchestrator dora) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageDto<DeploiementDto>>> Lister(
        Guid projetId, [FromQuery] Guid? environnementId, [FromQuery] int page = 1, [FromQuery] int taille = PageRequete.TailleParDefaut, CancellationToken ct = default) =>
        Ok(await orchestrateur.ListerAsync(projetId, environnementId, new PageRequete { Page = page, Taille = taille }, ct));

    /// <summary>Indicateurs DORA (fréquence, délai de livraison, taux d'échec, rétablissement) ; environnement PROD par défaut, fenêtre de 1 à 365 jours.</summary>
    [HttpGet("indicateurs")]
    public async Task<ActionResult<IndicateursDoraDto>> Indicateurs(Guid projetId, [FromQuery] Guid? environnementId, [FromQuery] int jours = 30, CancellationToken ct = default) =>
        Ok(await dora.ObtenirAsync(projetId, environnementId, jours, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DeploiementDto>> Obtenir(Guid projetId, Guid id, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, id, ct));

    [HttpPost]
    public async Task<ActionResult<DeploiementDto>> Declencher(Guid projetId, DeclencherDeploiementDto dto, CancellationToken ct)
    {
        var deploiement = await orchestrateur.DeclencherAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/deploiements/{deploiement.Id}", deploiement);
    }

    /// <summary>Approuve un déploiement PROD en attente (chef distinct du demandeur) : le pipeline GitLab est alors déclenché.</summary>
    [HttpPost("{id:guid}/approuver")]
    public async Task<ActionResult<DeploiementDto>> Approuver(Guid projetId, Guid id, CancellationToken ct) =>
        Ok(await orchestrateur.ApprouverAsync(projetId, id, ct));

    [HttpPost("{id:guid}/refuser")]
    public async Task<ActionResult<DeploiementDto>> Refuser(Guid projetId, Guid id, RefuserDeploiementDto? dto, CancellationToken ct) =>
        Ok(await orchestrateur.RefuserAsync(projetId, id, dto, ct));

    /// <summary>Rollback : redéploie la version précédente réussie de l'environnement (422 s'il n'y en a pas ; PROD soumis à approbation).</summary>
    [HttpPost("~/api/projets/{projetId:guid}/environnements/{environnementId:guid}/rollback")]
    public async Task<ActionResult<DeploiementDto>> Rollback(Guid projetId, Guid environnementId, CancellationToken ct)
    {
        var deploiement = await orchestrateur.RollbackAsync(projetId, environnementId, ct);
        return Created($"/api/projets/{projetId}/deploiements/{deploiement.Id}", deploiement);
    }
}
