using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>
/// Export / import d'un modèle au format d'échange JSON (<see cref="FormatEchangeModele"/>). Export : application/json, pièce jointe avec
/// <c>?telecharger=true</c>. Import : corps = fichier JSON, crée une nouvelle version BROUILLON (201) ; fichier refusé : 422 avec <c>erreurs</c>
/// (chemin JSON + message), rien n'est créé ; trop volumineux : 413 ; projet hors périmètre : 404 ; droit d'écriture : 403.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles")]
public sealed class EchangeModelesController(EchangeModeleOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("{modeleId:guid}/export")]
    public async Task<IActionResult> Exporter(Guid projetId, Guid modeleId, [FromQuery] bool telecharger, CancellationToken ct)
    {
        var (contenu, fichier) = await orchestrateur.ExporterAsync(projetId, modeleId, ct);
        return telecharger ? File(contenu, FormatEchangeModele.TypeContenu, fichier) : File(contenu, FormatEchangeModele.TypeContenu);
    }

    [HttpPost("import")]
    [RequestSizeLimit(FormatEchangeModele.TailleMaxOctets)]
    public async Task<IActionResult> Importer(Guid projetId, CancellationToken ct)
    {
        var (modele, erreurs) = await orchestrateur.ImporterAsync(projetId, Request.Body, ct);
        if (modele is null)
        {
            var probleme = ProblemDetailsFactory.CreateProblemDetails(HttpContext, StatusCodes.Status422UnprocessableEntity, "Règle métier non respectée.",
                detail: "Le fichier ne peut pas être importé : aucun élément n'a été créé.");
            probleme.Extensions["erreurs"] = erreurs;
            return UnprocessableEntity(probleme);
        }

        return Created($"/api/projets/{projetId}/modeles/{modele.Id}", modele);
    }
}
