using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Orchestration.Generation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Generation;

/// <summary>
/// Templates effectifs du projet (embarqués, globaux, surcharges du projet) et leur personnalisation : l'enregistrement fait un rendu d'essai dans le
/// bac à sable et rend 422 avec les erreurs (ligne, colonne) sans rien enregistrer. Projet hors périmètre ou template inconnu : 404 ; sans droit
/// d'écriture : 403 ; jeton de version dépassé : 409.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/generation/templates")]
public sealed class TemplatesGenerationController(TemplateGenerationOrchestrator orchestrateur) : ControllerBase
{
    private const string NomTemplate = "{nom:regex(^[[a-z0-9-]]{{1,100}}$)}";

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TemplateGenerationResumeDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpGet(NomTemplate)]
    public async Task<ActionResult<TemplateGenerationDto>> Obtenir(Guid projetId, string nom, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, nom, ct));

    [HttpPut(NomTemplate)]
    public async Task<IActionResult> Enregistrer(Guid projetId, string nom, SaisieTemplateGenerationDto dto, CancellationToken ct)
    {
        var resultat = await orchestrateur.EnregistrerAsync(projetId, nom, dto, ct);
        return resultat.Echec is null ? Ok(resultat.Template) : UnprocessableEntity(resultat.Echec);
    }

    /// <summary>Supprime la surcharge du projet : retour au template global ou embarqué.</summary>
    [HttpDelete(NomTemplate)]
    public async Task<IActionResult> Restaurer(Guid projetId, string nom, CancellationToken ct)
    {
        await orchestrateur.RestaurerAsync(projetId, nom, ct);
        return NoContent();
    }
}
