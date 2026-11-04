using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Orchestration.Generation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Generation;

/// <summary>
/// Configuration de génération du projet (valeurs par défaut tant qu'aucune n'est enregistrée). Projet hors périmètre : 404 ; écriture sans droit : 403,
/// projet clos : 422 ; jeton de version dépassé : 409 ; saisie invalide : 400.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/generation/configuration")]
public sealed class ConfigurationGenerationController(ConfigGenerationOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ConfigGenerationDto>> Obtenir(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, ct));

    [HttpPut]
    public async Task<ActionResult<ConfigGenerationDto>> Enregistrer(Guid projetId, SaisieConfigGenerationDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.EnregistrerAsync(projetId, dto, ct));

    /// <summary>Remet les valeurs par défaut (les templates surchargés sont conservés).</summary>
    [HttpDelete]
    public async Task<ActionResult<ConfigGenerationDto>> Reinitialiser(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ReinitialiserAsync(projetId, ct));
}
