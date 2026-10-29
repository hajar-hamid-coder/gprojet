using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Orchestration.Temps;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Temps;

/// <summary>Catégories d'activité. Lecture : tout utilisateur authentifié (actives seulement) ; administration : politique Administration.</summary>
[ApiController]
[Route("api/temps/categories-activite")]
public sealed class CategoriesActiviteController(CategorieActiviteOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategorieActiviteDto>>> Lister(CancellationToken ct) =>
        Ok(await orchestrateur.ListerPourSaisieAsync(ct));

    [HttpGet("administration")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<IReadOnlyList<CategorieActiviteDto>>> ListerToutes(CancellationToken ct) =>
        Ok(await orchestrateur.ListerToutesAsync(ct));

    [HttpPost]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<CategorieActiviteDto>> Creer(CreerCategorieActiviteDto dto, CancellationToken ct)
    {
        var cree = await orchestrateur.CreerAsync(dto, ct);
        return Created($"/api/temps/categories-activite/{cree.Id}", cree);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<CategorieActiviteDto>> Modifier(Guid id, ModifierCategorieActiviteDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(id, dto, ct));
}
