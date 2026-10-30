using System.Text;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>
/// MPD d'un modèle : script DDL PostgreSQL de son MLD (text/plain, pièce jointe avec <c>?telecharger=true</c>). Projet hors périmètre ou modèle
/// inconnu : 404 ; MLD jamais généré : 422 ; défaut de cohérence de gravité ERREUR : 422 avec le rapport (<c>defauts</c>).
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles/{modeleId:guid}/mpd")]
public sealed class MpdController(MpdOrchestrator orchestrateur) : ControllerBase
{
    private const string TypeSql = "text/plain; charset=utf-8";

    [HttpGet("sql")]
    public async Task<IActionResult> Sql(Guid projetId, Guid modeleId, [FromQuery] bool telecharger, CancellationToken ct)
    {
        var (sql, fichier, defauts) = await orchestrateur.GenererSqlAsync(projetId, modeleId, ct);
        if (sql is null)
        {
            var probleme = ProblemDetailsFactory.CreateProblemDetails(HttpContext, StatusCodes.Status422UnprocessableEntity, "Règle métier non respectée.",
                detail: "Le modèle a des défauts de cohérence bloquants : corrigez-les avant de générer le script SQL.");
            probleme.Extensions["defauts"] = defauts;
            return UnprocessableEntity(probleme);
        }

        return telecharger ? File(Encoding.UTF8.GetBytes(sql), TypeSql, fichier) : Content(sql, TypeSql);
    }
}
