using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Securite;
using Gprojet.Backend.Orchestration.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Securite;

/// <summary>Vulnérabilités d'un projet et import des rapports GitLab. Projet hors périmètre : 404 ; observateur : 403 ; JSON invalide : 400.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/vulnerabilites")]
public sealed class VulnerabilitesController(VulnerabiliteOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<VulnerabiliteDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    /// <summary>Import d'un rapport GitLab SAST / DAST / dépendances / conteneurs : un ticket VULNERABILITE par nouveau constat, les constats déjà connus sont ignorés.</summary>
    [HttpPost("import")]
    public async Task<ActionResult<ResultatImportSecuriteDto>> Importer(Guid projetId, ImporterRapportSecuriteDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ImporterAsync(projetId, dto, ct));
}
