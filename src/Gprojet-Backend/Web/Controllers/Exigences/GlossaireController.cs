using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Orchestration.Exigences;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Exigences;

/// <summary>Glossaire d'un projet. Terme déjà défini (insensible à la casse) : 409. Projet hors périmètre : 404 ; observateur : 403.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/glossaire")]
public sealed class GlossaireController(ReferentielExigencesOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TermeGlossaireDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerTermesAsync(projetId, ct));

    [HttpPost]
    public async Task<ActionResult<TermeGlossaireDto>> Creer(Guid projetId, SaisieTermeGlossaireDto dto, CancellationToken ct)
    {
        var terme = await orchestrateur.CreerTermeAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/glossaire", terme);
    }

    [HttpPut("{termeId:guid}")]
    public async Task<ActionResult<TermeGlossaireDto>> Modifier(Guid projetId, Guid termeId, SaisieTermeGlossaireDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierTermeAsync(projetId, termeId, dto, ct));

    [HttpDelete("{termeId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid termeId, CancellationToken ct)
    {
        await orchestrateur.SupprimerTermeAsync(projetId, termeId, ct);
        return NoContent();
    }
}
