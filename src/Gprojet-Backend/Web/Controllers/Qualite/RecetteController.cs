using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Qualite;
using Gprojet.Backend.Orchestration.Qualite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Qualite;

/// <summary>
/// Cahier de recette d'un projet : plans (PT-nnn), cas (CT-nnn), campagnes (CAM-nnn), exécutions et anomalies. Projet hors périmètre : 404 (PeutVoirProjet) ;
/// droit d'écriture contrôlé par le cas d'usage (observateur : 403) ; plan archivé ou campagne terminée : 409.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/recette")]
public sealed class RecetteController(RecetteOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("plans")]
    public async Task<ActionResult<IReadOnlyList<PlanTestDto>>> ListerPlans(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerPlansAsync(projetId, ct));

    [HttpGet("plans/{planId:guid}")]
    public async Task<ActionResult<PlanTestDto>> ObtenirPlan(Guid projetId, Guid planId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirPlanAsync(projetId, planId, ct));

    [HttpPost("plans")]
    public async Task<ActionResult<PlanTestDto>> CreerPlan(Guid projetId, SaisiePlanTestDto dto, CancellationToken ct)
    {
        var plan = await orchestrateur.CreerPlanAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/recette/plans/{plan.Id}", plan);
    }

    [HttpPut("plans/{planId:guid}")]
    public async Task<ActionResult<PlanTestDto>> ModifierPlan(Guid projetId, Guid planId, SaisiePlanTestDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierPlanAsync(projetId, planId, dto, ct));

    /// <summary>Transition invalide ou validation d'un plan sans cas actif : 409.</summary>
    [HttpPut("plans/{planId:guid}/statut")]
    public async Task<ActionResult<PlanTestDto>> ChangerStatutPlan(Guid projetId, Guid planId, ChangerStatutPlanTestDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ChangerStatutPlanAsync(projetId, planId, dto, ct));

    /// <summary>Génère un cas par critère d'acceptation pas encore couvert dans le plan (idempotent).</summary>
    [HttpPost("plans/{planId:guid}/generer")]
    public async Task<ActionResult<GenerationCahierDto>> Generer(Guid projetId, Guid planId, CancellationToken ct) =>
        Ok(await orchestrateur.GenererCahierAsync(projetId, planId, ct));

    [HttpGet("plans/{planId:guid}/cas")]
    public async Task<ActionResult<IReadOnlyList<CasTestDto>>> ListerCas(Guid projetId, Guid planId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerCasAsync(projetId, planId, ct));

    [HttpPost("plans/{planId:guid}/cas")]
    public async Task<ActionResult<CasTestDto>> CreerCas(Guid projetId, Guid planId, SaisieCasTestDto dto, CancellationToken ct)
    {
        var cas = await orchestrateur.CreerCasAsync(projetId, planId, dto, ct);
        return Created($"/api/projets/{projetId}/recette/plans/{planId}/cas", cas);
    }

    [HttpPut("cas/{casId:guid}")]
    public async Task<ActionResult<CasTestDto>> ModifierCas(Guid projetId, Guid casId, SaisieCasTestDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierCasAsync(projetId, casId, dto, ct));

    [HttpGet("campagnes")]
    public async Task<ActionResult<IReadOnlyList<CampagneTestDto>>> ListerCampagnes(Guid projetId, [FromQuery] Guid? planId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerCampagnesAsync(projetId, planId, ct));

    /// <summary>Campagne, cas du plan et exécutions (exécution pas à pas).</summary>
    [HttpGet("campagnes/{campagneId:guid}")]
    public async Task<ActionResult<DetailCampagneTestDto>> ObtenirCampagne(Guid projetId, Guid campagneId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirCampagneAsync(projetId, campagneId, ct));

    [HttpPost("campagnes")]
    public async Task<ActionResult<CampagneTestDto>> CreerCampagne(Guid projetId, SaisieCampagneTestDto dto, CancellationToken ct)
    {
        var campagne = await orchestrateur.CreerCampagneAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/recette/campagnes/{campagne.Id}", campagne);
    }

    [HttpPost("campagnes/{campagneId:guid}/demarrer")]
    public async Task<ActionResult<CampagneTestDto>> Demarrer(Guid projetId, Guid campagneId, CancellationToken ct) =>
        Ok(await orchestrateur.DemarrerCampagneAsync(projetId, campagneId, ct));

    [HttpPost("campagnes/{campagneId:guid}/terminer")]
    public async Task<ActionResult<CampagneTestDto>> Terminer(Guid projetId, Guid campagneId, CancellationToken ct) =>
        Ok(await orchestrateur.TerminerCampagneAsync(projetId, campagneId, ct));

    /// <summary>Résultat d'une exécution « non exécutée » ; déjà exécutée ou campagne terminée : 409.</summary>
    [HttpPut("campagnes/{campagneId:guid}/executions/{executionId:guid}")]
    public async Task<ActionResult<ExecutionTestDto>> Executer(Guid projetId, Guid campagneId, Guid executionId, ExecuterTestDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ExecuterAsync(projetId, campagneId, executionId, dto, ct));

    [HttpPost("campagnes/{campagneId:guid}/executions/{executionId:guid}/retest")]
    public async Task<ActionResult<ExecutionTestDto>> Retester(Guid projetId, Guid campagneId, Guid executionId, CancellationToken ct) =>
        Ok(await orchestrateur.RetesterAsync(projetId, campagneId, executionId, ct));

    /// <summary>Ouvre un ticket ANOMALIE_RECETTE lié à l'exigence depuis une exécution en échec (409 sinon ou si déjà ouvert).</summary>
    [HttpPost("campagnes/{campagneId:guid}/executions/{executionId:guid}/anomalie")]
    public async Task<ActionResult<AnomalieRecetteDto>> CreerAnomalie(Guid projetId, Guid campagneId, Guid executionId, CreerAnomalieDto dto, CancellationToken ct)
    {
        var anomalie = await orchestrateur.CreerAnomalieAsync(projetId, campagneId, executionId, dto, ct);
        return Created($"/api/projets/{projetId}/tickets/{anomalie.TicketId}", anomalie);
    }

    /// <summary>Import d'un rapport JUnit de pipeline GitLab : exécutions automatiques des cas automatisés (rapprochés par classname.name) ; XML invalide : 400 ; campagne terminée : 409.</summary>
    [HttpPost("campagnes/{campagneId:guid}/import-junit")]
    public async Task<ActionResult<ResultatImportJunitDto>> ImporterJunit(Guid projetId, Guid campagneId, ImporterRapportJunitDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ImporterJunitAsync(projetId, campagneId, dto, ct));

    /// <summary>PV de recette (VABF / VSR) généré depuis la campagne : cas passés, échoués, non exécutés, réserves, couverture ; brouillon ou validé.</summary>
    [HttpGet("campagnes/{campagneId:guid}/pv")]
    public async Task<ActionResult<PvRecetteDto>> ObtenirPv(Guid projetId, Guid campagneId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirPvAsync(projetId, campagneId, ct));

    /// <summary>Remplace les réserves du PV ; PV validé : 409.</summary>
    [HttpPut("campagnes/{campagneId:guid}/pv/reserves")]
    public async Task<ActionResult<PvRecetteDto>> ModifierReservesPv(Guid projetId, Guid campagneId, ReservesPvDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierReservesPvAsync(projetId, campagneId, dto, ct));

    /// <summary>Validation métier du PV (chef de projet ou chef habilité : 403 sinon) ; campagne non terminée ou PV déjà validé : 409. Tracée dans l'historique.</summary>
    [HttpPost("campagnes/{campagneId:guid}/pv/valider")]
    public async Task<ActionResult<PvRecetteDto>> ValiderPv(Guid projetId, Guid campagneId, ReservesPvDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ValiderPvAsync(projetId, campagneId, dto, ct));

    /// <summary>Dette, couverture et problèmes SonarQube (optionnel, H-012) ; non configuré : <c>disponible</c> faux, indicateurs absents.</summary>
    [HttpGet("qualite-code")]
    public async Task<ActionResult<QualiteCodeDto>> QualiteCode(Guid projetId, [FromQuery] string? cle, CancellationToken ct) =>
        Ok(await orchestrateur.QualiteCodeAsync(projetId, cle, ct));

    [HttpGet("couverture")]
    public async Task<ActionResult<CouvertureExigencesDto>> Couverture(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.CouvertureAsync(projetId, ct));
}
