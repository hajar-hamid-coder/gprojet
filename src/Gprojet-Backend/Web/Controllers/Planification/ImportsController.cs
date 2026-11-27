using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Planification;

/// <summary>Imports Jira, Redmine, Trello, CSV et Excel dans une phase du projet (P16-T06). Projet ou phase hors périmètre : 404 ; fichier invalide : 400 ; droits d'écriture : 403.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/imports")]
public sealed class ImportsController(ImportOrchestrator orchestrateur) : ControllerBase
{
    /// <summary>Simulation : le rapport qu'aurait l'import (statuts déduits, éléments rejetés) sans rien écrire.</summary>
    [HttpPost("simulation")]
    public async Task<ActionResult<RapportImportDto>> Simuler(Guid projetId, ImporterProjetDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.SimulerAsync(projetId, dto, ct));

    [HttpPost]
    public async Task<ActionResult<RapportImportDto>> Importer(Guid projetId, ImporterProjetDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ImporterAsync(projetId, dto, ct));
}
