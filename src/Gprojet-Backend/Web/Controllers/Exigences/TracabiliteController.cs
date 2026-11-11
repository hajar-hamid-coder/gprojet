using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Orchestration.Exigences;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Exigences;

/// <summary>Matrice de traçabilité d'un projet (lecture, observateur compris). Projet hors périmètre : 404 (PeutVoirProjet).</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/exigences/tracabilite")]
public sealed class TracabiliteController(TracabiliteOrchestrator orchestrateur) : ControllerBase
{
    /// <summary>Lignes par exigence courante avec leurs maillons regroupés par type, statut de couverture et couverture par colonne.</summary>
    [HttpGet]
    public async Task<ActionResult<MatriceTracabiliteDto>> Matrice(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.MatriceAsync(projetId, ct));

    /// <summary>Trous de traçabilité (exigence sans écran, sans entité, sans ticket ; écran ou entité sans exigence) et totaux par type.</summary>
    [HttpGet("trous")]
    public async Task<ActionResult<TrousTracabiliteDto>> Trous(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.TrousAsync(projetId, ct));

    /// <summary>Export CSV de la matrice (UTF-8 avec BOM, séparateur point-virgule, formules neutralisées).</summary>
    [HttpGet("export")]
    public async Task<IActionResult> Exporter(Guid projetId, [FromQuery] string? format, CancellationToken ct)
    {
        var f = await orchestrateur.ExporterAsync(projetId, format, ct);
        return File(f.Contenu, f.TypeMime, f.Nom); // nom assaini (ASCII) ; File() produit l'en-tête Content-Disposition
    }
}
