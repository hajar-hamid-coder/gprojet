using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>Diagrammes (MCD, classes, documentaires) d'un modèle, placement de leurs éléments et liens tracés dans l'éditeur.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles/{modeleId:guid}/diagrammes")]
public sealed class DiagrammesController(DiagrammeOrchestrator orchestrateur, ExportDiagrammeOrchestrator export) : ControllerBase
{
    /// <summary>Export SVG (MCD / classes) ou PDF ; <c>?telecharger=true</c> en pièce jointe. Le PNG est produit par le navigateur.</summary>
    [HttpGet("{diagrammeId:guid}/export")]
    public async Task<IActionResult> Exporter(Guid projetId, Guid modeleId, Guid diagrammeId, [FromQuery] FormatExportDiagrammeDto format, [FromQuery] bool telecharger, CancellationToken ct)
    {
        var (contenu, type, fichier) = await export.ExporterAsync(projetId, modeleId, diagrammeId, format, ct);
        return telecharger ? File(contenu, type, fichier) : File(contenu, type);
    }


    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DiagrammeDto>>> Lister(Guid projetId, Guid modeleId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, modeleId, ct));

    [HttpGet("{diagrammeId:guid}")]
    public async Task<ActionResult<DiagrammeDto>> Obtenir(Guid projetId, Guid modeleId, Guid diagrammeId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, modeleId, diagrammeId, ct));

    [HttpPost]
    public async Task<ActionResult<DiagrammeDto>> Creer(Guid projetId, Guid modeleId, SaisieDiagrammeDto dto, CancellationToken ct)
    {
        var diagramme = await orchestrateur.CreerAsync(projetId, modeleId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/diagrammes/{diagramme.Id}", diagramme);
    }

    [HttpPut("{diagrammeId:guid}")]
    public async Task<ActionResult<DiagrammeDto>> Modifier(Guid projetId, Guid modeleId, Guid diagrammeId, SaisieDiagrammeDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, modeleId, diagrammeId, dto, ct));

    [HttpDelete("{diagrammeId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid modeleId, Guid diagrammeId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, modeleId, diagrammeId, ct);
        return NoContent();
    }

    [HttpPost("{diagrammeId:guid}/elements")]
    public async Task<ActionResult<ElementDiagrammeDto>> AjouterElement(Guid projetId, Guid modeleId, Guid diagrammeId, SaisieElementDiagrammeDto dto, CancellationToken ct)
    {
        var element = await orchestrateur.AjouterElementAsync(projetId, modeleId, diagrammeId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/diagrammes/{diagrammeId}", element);
    }

    [HttpPut("{diagrammeId:guid}/elements/{elementId:guid}/position")]
    public async Task<ActionResult<ElementDiagrammeDto>> Deplacer(Guid projetId, Guid modeleId, Guid diagrammeId, Guid elementId, PositionElementDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.DeplacerElementAsync(projetId, modeleId, diagrammeId, elementId, dto, ct));

    [HttpDelete("{diagrammeId:guid}/elements/{elementId:guid}")]
    public async Task<IActionResult> RetirerElement(Guid projetId, Guid modeleId, Guid diagrammeId, Guid elementId, CancellationToken ct)
    {
        await orchestrateur.RetirerElementAsync(projetId, modeleId, diagrammeId, elementId, ct);
        return NoContent();
    }

    [HttpPost("{diagrammeId:guid}/liens")]
    public async Task<ActionResult<LienDiagrammeDto>> CreerLien(Guid projetId, Guid modeleId, Guid diagrammeId, SaisieLienDiagrammeDto dto, CancellationToken ct)
    {
        var lien = await orchestrateur.CreerLienAsync(projetId, modeleId, diagrammeId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/associations/{lien.Association.Id}", lien);
    }
}
