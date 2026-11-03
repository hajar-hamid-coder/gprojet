using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>
/// Versions d'un modèle : nouvelle version par copie profonde (201, BROUILLON), comparaison de deux versions et circuit de validation
/// (BROUILLON → EN_VALIDATION → VALIDE → FIGE). Projet hors périmètre : 404 ; droits : 403 ; transition impossible, cohérence en erreur, modèle figé : 422.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles")]
public sealed class VersionsModelesController(
    EchangeModeleOrchestrator copie,
    ComparaisonModeleOrchestrator comparaison,
    ValidationModeleOrchestrator validation) : ControllerBase
{
    /// <summary>Crée la version suivante du projet en copiant le modèle (éléments et diagrammes).</summary>
    [HttpPost("{modeleId:guid}/versions")]
    public async Task<ActionResult<ModeleDto>> NouvelleVersion(Guid projetId, Guid modeleId, CancellationToken ct)
    {
        var modele = await copie.NouvelleVersionAsync(projetId, modeleId, ct);
        return Created($"/api/projets/{projetId}/modeles/{modele.Id}", modele);
    }

    /// <summary>Différences entre deux versions du projet (ajouts, suppressions, modifications), triées et sans identifiant ; vide si identiques.</summary>
    [HttpGet("comparer")]
    public async Task<ActionResult<IReadOnlyList<ChangementModeleDto>>> Comparer(Guid projetId, [FromQuery] Guid de, [FromQuery] Guid vers, CancellationToken ct) =>
        Ok(await comparaison.ComparerAsync(projetId, de, vers, ct));

    [HttpGet("{modeleId:guid}/validation")]
    public async Task<ActionResult<EtatValidationModeleDto>> Etat(Guid projetId, Guid modeleId, CancellationToken ct) =>
        Ok(await validation.EtatAsync(projetId, modeleId, ct));

    [HttpPost("{modeleId:guid}/validation")]
    public async Task<ActionResult<ModeleDto>> Transitionner(Guid projetId, Guid modeleId, TransitionModeleDto dto, CancellationToken ct) =>
        Ok(await validation.TransitionnerAsync(projetId, modeleId, dto, ct));
}
