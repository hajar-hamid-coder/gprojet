using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>
/// MLD dérivé d'un modèle. Projet hors périmètre ou modèle inconnu : 404 ; génération : droit d'écriture du modèle (403 / 422 si non brouillon),
/// 422 avec le rapport de cohérence (<c>defauts</c>) si le modèle a un défaut de gravité ERREUR.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles/{modeleId:guid}/mld")]
public sealed class MldController(MldOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<MldDto>> Lire(Guid projetId, Guid modeleId, CancellationToken ct) =>
        Ok(await orchestrateur.LireAsync(projetId, modeleId, ct));

    /// <summary>(Re)génère le MLD depuis le MCD : tables, colonnes, clés étrangères, contraintes recalculées et conflits de surcharge.</summary>
    [HttpPost("generer")]
    public async Task<ActionResult<MldDto>> Generer(Guid projetId, Guid modeleId, CancellationToken ct)
    {
        var (mld, defauts) = await orchestrateur.GenererAsync(projetId, modeleId, ct);
        if (mld is not null)
        {
            return Ok(mld);
        }

        var probleme = ProblemDetailsFactory.CreateProblemDetails(HttpContext, StatusCodes.Status422UnprocessableEntity, "Règle métier non respectée.",
            detail: "Le modèle a des défauts de cohérence bloquants : corrigez-les avant de générer le MLD.");
        probleme.Extensions["defauts"] = defauts;
        return UnprocessableEntity(probleme);
    }
}
