using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>Démarrage et validation de fin de phase (gate). Projet hors périmètre : 404 (PeutVoirProjet) ; droits contrôlés par le cas d'usage (403).</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/phases/{phaseId:guid}")]
public sealed class ValidationsPhaseController(ValidationPhaseOrchestrator orchestrateur) : ControllerBase
{
    [HttpPost("demarrage")]
    public async Task<ActionResult<PhaseDto>> Demarrer(Guid projetId, Guid phaseId, CancellationToken ct) =>
        Ok(await orchestrateur.DemarrerAsync(projetId, phaseId, ct));

    [HttpGet("validations")]
    public async Task<ActionResult<IReadOnlyList<ValidationPhaseDto>>> Lister(Guid projetId, Guid phaseId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, phaseId, ct));

    [HttpPost("soumission")]
    public async Task<ActionResult<ValidationPhaseDto>> Soumettre(Guid projetId, Guid phaseId, CancellationToken ct) =>
        Ok(await orchestrateur.SoumettreAsync(projetId, phaseId, ct));

    [HttpPost("decision")]
    public async Task<ActionResult<ValidationPhaseDto>> Decider(Guid projetId, Guid phaseId, DeciderValidationPhaseDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DeciderAsync(projetId, phaseId, dto, ct));
}
