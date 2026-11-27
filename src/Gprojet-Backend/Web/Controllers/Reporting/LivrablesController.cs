using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Reporting;
using Gprojet.Backend.Orchestration.Reporting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Reporting;

/// <summary>Livrables documentaires du projet (SFG, SFD, dossier de conception, DAT, dictionnaire de données, cahier de recette) en Word ou PDF. Projet hors périmètre : 404.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/livrables")]
public sealed class LivrablesController(LivrablesOrchestrator orchestrateur) : ControllerBase
{
    /// <summary><c>?format=word</c> (défaut) ou <c>pdf</c> ; type ou format inconnu : 400.</summary>
    [HttpGet("{type}")]
    public async Task<IActionResult> Generer(Guid projetId, TypeLivrableDto type, [FromQuery] FormatLivrableDto format, CancellationToken ct)
    {
        var f = await orchestrateur.GenererAsync(projetId, type, format, ct);
        return File(f.Contenu, f.TypeMime, f.Nom);
    }
}
