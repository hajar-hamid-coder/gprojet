using System.Text;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Cadrage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Cadrage;

/// <summary>Note de cadrage Markdown téléchargeable. Projet hors périmètre : 404 (PeutVoirProjet).</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/cadrage/note")]
public sealed class NoteCadrageController(NoteCadrageOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Obtenir(Guid projetId, CancellationToken ct)
    {
        var note = await orchestrateur.GenererAsync(projetId, ct);
        // Le nom de fichier est déjà assaini (ASCII) ; File() produit l'en-tête Content-Disposition correctement encodé.
        return File(Encoding.UTF8.GetBytes(note.Contenu), "text/markdown; charset=utf-8", note.NomFichier);
    }
}
