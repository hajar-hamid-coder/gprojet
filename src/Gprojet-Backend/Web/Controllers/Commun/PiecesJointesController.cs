using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Commun;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace Gprojet.Backend.Web.Controllers.Commun;

/// <summary>Pièces jointes d'un projet, d'une phase, d'une tâche ou d'un ticket. Élément ou pièce hors périmètre : 404 ; fichier trop gros : 413 ; extension interdite : 400.</summary>
[ApiController]
[Route("api/pieces-jointes")]
public sealed class PiecesJointesController(PieceJointeOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PieceJointeDto>>> Lister([FromQuery] TypeDeCibleCommentaire typeCible, [FromQuery] Guid cibleId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(typeCible, cibleId, ct));

    /// <summary>Corps multipart/form-data lu en flux (première partie fichier) ; la limite de taille est appliquée pendant la lecture, pas par Kestrel.</summary>
    [HttpPost]
    [DisableRequestSizeLimit]
    [SansLectureDuFormulaire]
    public async Task<ActionResult<PieceJointeDto>> Televerser([FromQuery] TypeDeCibleCommentaire typeCible, [FromQuery] Guid cibleId, CancellationToken ct)
    {
        if (!MediaTypeHeaderValue.TryParse(Request.ContentType, out var media) || !media.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase)
            || HeaderUtilities.RemoveQuotes(media.Boundary).Value is not { Length: > 0 } limite)
        {
            return Problem("Le corps doit être de type multipart/form-data.", statusCode: StatusCodes.Status400BadRequest, title: "Requête invalide.");
        }

        var lecteur = new MultipartReader(limite, Request.Body);
        MultipartSection? section;
        while ((section = await lecteur.ReadNextSectionAsync(ct)) is not null)
        {
            if (ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition) && disposition.IsFileDisposition())
            {
                var nom = disposition.FileName.Value ?? string.Empty;
                var piece = await orchestrateur.TeleverserAsync(new TeleversementPieceJointeDto(typeCible, cibleId, nom), section.Body, ct);
                return Created($"/api/pieces-jointes/{piece.Id}/contenu", piece);
            }
        }

        return Problem("Aucun fichier dans la requête.", statusCode: StatusCodes.Status400BadRequest, title: "Requête invalide.");
    }

    [HttpGet("{id:guid}/contenu")]
    public async Task<IActionResult> Telecharger(Guid id, CancellationToken ct)
    {
        var fichier = await orchestrateur.TelechargerAsync(id, ct);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(fichier.Flux, fichier.TypeMime, fichier.NomFichier); // nom fourni = Content-Disposition: attachment
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Supprimer(Guid id, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(id, ct);
        return NoContent();
    }
}
