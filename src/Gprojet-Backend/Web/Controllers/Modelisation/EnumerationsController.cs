using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>Énumérations d'un modèle et leurs valeurs.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles/{modeleId:guid}/enumerations")]
public sealed class EnumerationsController(EnumerationOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EnumerationDto>>> Lister(Guid projetId, Guid modeleId, [FromQuery] Guid? moduleId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, modeleId, moduleId, ct));

    [HttpGet("{enumerationId:guid}")]
    public async Task<ActionResult<EnumerationDto>> Obtenir(Guid projetId, Guid modeleId, Guid enumerationId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, modeleId, enumerationId, ct));

    [HttpPost]
    public async Task<ActionResult<EnumerationDto>> Creer(Guid projetId, Guid modeleId, SaisieEnumerationDto dto, CancellationToken ct)
    {
        var enumeration = await orchestrateur.CreerAsync(projetId, modeleId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/enumerations/{enumeration.Id}", enumeration);
    }

    [HttpPut("{enumerationId:guid}")]
    public async Task<ActionResult<EnumerationDto>> Modifier(Guid projetId, Guid modeleId, Guid enumerationId, SaisieEnumerationDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, modeleId, enumerationId, dto, ct));

    [HttpDelete("{enumerationId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid modeleId, Guid enumerationId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, modeleId, enumerationId, ct);
        return NoContent();
    }

    [HttpPost("{enumerationId:guid}/valeurs")]
    public async Task<ActionResult<ValeurEnumerationDto>> AjouterValeur(Guid projetId, Guid modeleId, Guid enumerationId, SaisieValeurEnumerationDto dto, CancellationToken ct)
    {
        var valeur = await orchestrateur.AjouterValeurAsync(projetId, modeleId, enumerationId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/enumerations/{enumerationId}", valeur);
    }

    [HttpPut("{enumerationId:guid}/valeurs/{valeurId:guid}")]
    public async Task<ActionResult<ValeurEnumerationDto>> ModifierValeur(Guid projetId, Guid modeleId, Guid enumerationId, Guid valeurId, SaisieValeurEnumerationDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierValeurAsync(projetId, modeleId, enumerationId, valeurId, dto, ct));

    [HttpDelete("{enumerationId:guid}/valeurs/{valeurId:guid}")]
    public async Task<IActionResult> SupprimerValeur(Guid projetId, Guid modeleId, Guid enumerationId, Guid valeurId, CancellationToken ct)
    {
        await orchestrateur.SupprimerValeurAsync(projetId, modeleId, enumerationId, valeurId, ct);
        return NoContent();
    }
}
