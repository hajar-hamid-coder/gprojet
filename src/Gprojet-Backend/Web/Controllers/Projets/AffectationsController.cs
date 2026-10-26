using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Orchestration.Projets;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Projets;

/// <summary>
/// Affectation en cascade d'un projet et lecture de sa chaîne. Projet hors périmètre : 404 ; droit d'agir contrôlé par le
/// cas d'usage (403) en attendant les politiques nommées (P5-T06).
/// </summary>
[ApiController]
[Route("api/projets/{projetId:guid}/affectations")]
public sealed class AffectationsController(AffectationOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AffectationDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpPost]
    public async Task<ActionResult<AffectationDto>> Affecter(Guid projetId, AffecterProjetDto dto, CancellationToken ct) =>
        Created($"/api/projets/{projetId}/affectations", await orchestrateur.AffecterAsync(projetId, dto, ct));

    [HttpPost("{affectationId:guid}/acceptation")]
    public async Task<ActionResult<AffectationDto>> Accepter(Guid projetId, Guid affectationId, CancellationToken ct) =>
        Ok(await orchestrateur.AccepterAsync(projetId, affectationId, ct));

    [HttpPost("{affectationId:guid}/renvoi")]
    public async Task<ActionResult<AffectationDto>> Renvoyer(Guid projetId, Guid affectationId, RenvoyerAffectationDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.RenvoyerAsync(projetId, affectationId, dto, ct));

    [HttpPost("{affectationId:guid}/annulation")]
    public async Task<ActionResult<AffectationDto>> Annuler(Guid projetId, Guid affectationId, CancellationToken ct) =>
        Ok(await orchestrateur.AnnulerAsync(projetId, affectationId, ct));

    [HttpPost("{affectationId:guid}/reaffectation")]
    public async Task<ActionResult<AffectationDto>> Reaffecter(Guid projetId, Guid affectationId, ReaffecterProjetDto dto, CancellationToken ct) =>
        Created($"/api/projets/{projetId}/affectations", await orchestrateur.ReaffecterAsync(projetId, affectationId, dto, ct));
}
