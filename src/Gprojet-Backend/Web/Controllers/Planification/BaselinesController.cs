using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>Baselines d'un projet (photos immuables du planning) et comparaison au planning actuel. Projet hors périmètre : 404 (PeutVoirProjet) ; création : 403 / 422 par le cas d'usage.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/baselines")]
public sealed class BaselinesController(BaselineOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BaselineDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpPost]
    public async Task<ActionResult<BaselineDto>> Creer(Guid projetId, SaisieBaselineDto dto, CancellationToken ct)
    {
        var baseline = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/baselines/{baseline.Id}", baseline);
    }

    [HttpGet("{baselineId:guid}")]
    public async Task<ActionResult<BaselineDetailDto>> Obtenir(Guid projetId, Guid baselineId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, baselineId, ct));

    [HttpGet("{baselineId:guid}/comparaison")]
    public async Task<ActionResult<ComparaisonBaselineDto>> Comparer(Guid projetId, Guid baselineId, CancellationToken ct) =>
        Ok(await orchestrateur.ComparerAsync(projetId, baselineId, ct));
}
