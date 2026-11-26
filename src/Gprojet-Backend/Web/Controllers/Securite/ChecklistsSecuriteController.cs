using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Securite;
using Gprojet.Backend.Orchestration.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Securite;

/// <summary>Checklists de sécurité (OWASP Top 10, ASVS) d'un projet ou d'une phase. Projet hors périmètre : 404 ; observateur : 403 ; données invalides : 400.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/checklists-securite")]
public sealed class ChecklistsSecuriteController(ChecklistSecuriteOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ChecklistSecuriteDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    /// <summary>Crée une checklist à partir d'un modèle ; ses points démarrent à A_VERIFIER.</summary>
    [HttpPost]
    public async Task<ActionResult<ChecklistSecuriteDto>> Creer(Guid projetId, SaisieChecklistSecuriteDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.CreerAsync(projetId, dto, ct));

    /// <summary>Pose le verdict d'un point ; la checklist devient TERMINEE quand plus aucun point n'est A_VERIFIER.</summary>
    [HttpPut("{checklistId:guid}/points/{pointId:guid}")]
    public async Task<ActionResult<ChecklistSecuriteDto>> DeciderPoint(Guid projetId, Guid checklistId, Guid pointId, DeciderPointControleDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DeciderPointAsync(projetId, checklistId, pointId, dto, ct));
}
