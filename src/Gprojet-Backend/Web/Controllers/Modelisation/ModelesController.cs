using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>Modèles de domaine d'un projet (versions) et leurs modules. Projet hors périmètre : 404 ; droit d'écriture contrôlé par le cas d'usage (403).</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles")]
public sealed class ModelesController(ModeleOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ModeleDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpGet("{modeleId:guid}")]
    public async Task<ActionResult<ModeleDto>> Obtenir(Guid projetId, Guid modeleId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, modeleId, ct));

    /// <summary>Rapport de cohérence du modèle (défauts triés par gravité, code puis élément ; vide si le modèle est cohérent).</summary>
    [HttpGet("{modeleId:guid}/coherence")]
    public async Task<ActionResult<IReadOnlyList<DefautCoherenceDto>>> Coherence(Guid projetId, Guid modeleId, CancellationToken ct) =>
        Ok(await orchestrateur.ControlerCoherenceAsync(projetId, modeleId, ct));

    /// <summary>Crée la version suivante du modèle du projet.</summary>
    [HttpPost]
    public async Task<ActionResult<ModeleDto>> Creer(Guid projetId, SaisieModeleDto dto, CancellationToken ct)
    {
        var modele = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modele.Id}", modele);
    }

    [HttpPut("{modeleId:guid}")]
    public async Task<ActionResult<ModeleDto>> Modifier(Guid projetId, Guid modeleId, SaisieModeleDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, modeleId, dto, ct));

    [HttpDelete("{modeleId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid modeleId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, modeleId, ct);
        return NoContent();
    }

    [HttpGet("{modeleId:guid}/modules")]
    public async Task<ActionResult<IReadOnlyList<ModuleDto>>> ListerModules(Guid projetId, Guid modeleId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerModulesAsync(projetId, modeleId, ct));

    [HttpGet("{modeleId:guid}/modules/{moduleId:guid}")]
    public async Task<ActionResult<ModuleDto>> ObtenirModule(Guid projetId, Guid modeleId, Guid moduleId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirModuleAsync(projetId, modeleId, moduleId, ct));

    [HttpPost("{modeleId:guid}/modules")]
    public async Task<ActionResult<ModuleDto>> CreerModule(Guid projetId, Guid modeleId, SaisieModuleDto dto, CancellationToken ct)
    {
        var module = await orchestrateur.CreerModuleAsync(projetId, modeleId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/modules/{module.Id}", module);
    }

    [HttpPut("{modeleId:guid}/modules/{moduleId:guid}")]
    public async Task<ActionResult<ModuleDto>> ModifierModule(Guid projetId, Guid modeleId, Guid moduleId, SaisieModuleDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierModuleAsync(projetId, modeleId, moduleId, dto, ct));

    [HttpDelete("{modeleId:guid}/modules/{moduleId:guid}")]
    public async Task<IActionResult> SupprimerModule(Guid projetId, Guid modeleId, Guid moduleId, CancellationToken ct)
    {
        await orchestrateur.SupprimerModuleAsync(projetId, modeleId, moduleId, ct);
        return NoContent();
    }
}
