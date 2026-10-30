using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Modelisation;

/// <summary>Méthodes d'une entité et leurs paramètres.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles/{modeleId:guid}/entites/{entiteId:guid}/methodes")]
public sealed class MethodesController(MethodeOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MethodeDto>>> Lister(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, modeleId, entiteId, ct));

    [HttpPost]
    public async Task<ActionResult<MethodeDto>> Creer(Guid projetId, Guid modeleId, Guid entiteId, SaisieMethodeDto dto, CancellationToken ct)
    {
        var methode = await orchestrateur.CreerAsync(projetId, modeleId, entiteId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/entites/{entiteId}/methodes", methode);
    }

    [HttpPut("{methodeId:guid}")]
    public async Task<ActionResult<MethodeDto>> Modifier(Guid projetId, Guid modeleId, Guid entiteId, Guid methodeId, SaisieMethodeDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, modeleId, entiteId, methodeId, dto, ct));

    [HttpDelete("{methodeId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid modeleId, Guid entiteId, Guid methodeId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, modeleId, entiteId, methodeId, ct);
        return NoContent();
    }

    [HttpPost("{methodeId:guid}/parametres")]
    public async Task<ActionResult<ParametreMethodeDto>> AjouterParametre(Guid projetId, Guid modeleId, Guid entiteId, Guid methodeId, SaisieParametreMethodeDto dto, CancellationToken ct)
    {
        var parametre = await orchestrateur.AjouterParametreAsync(projetId, modeleId, entiteId, methodeId, dto, ct);
        return Created($"/api/projets/{projetId}/modeles/{modeleId}/entites/{entiteId}/methodes", parametre);
    }

    [HttpPut("{methodeId:guid}/parametres/{parametreId:guid}")]
    public async Task<ActionResult<ParametreMethodeDto>> ModifierParametre(Guid projetId, Guid modeleId, Guid entiteId, Guid methodeId, Guid parametreId, SaisieParametreMethodeDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierParametreAsync(projetId, modeleId, entiteId, methodeId, parametreId, dto, ct));

    [HttpDelete("{methodeId:guid}/parametres/{parametreId:guid}")]
    public async Task<IActionResult> SupprimerParametre(Guid projetId, Guid modeleId, Guid entiteId, Guid methodeId, Guid parametreId, CancellationToken ct)
    {
        await orchestrateur.SupprimerParametreAsync(projetId, modeleId, entiteId, methodeId, parametreId, ct);
        return NoContent();
    }
}
