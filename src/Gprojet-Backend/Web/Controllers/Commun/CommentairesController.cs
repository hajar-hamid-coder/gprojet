using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Commun;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Commun;

/// <summary>Commentaires d'un projet, d'une phase, d'une tâche ou d'un ticket. Élément hors périmètre : 404 ; modification et suppression : auteur seul (403).</summary>
[ApiController]
[Route("api/commentaires")]
public sealed class CommentairesController(CommentaireOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CommentaireDto>>> Lister([FromQuery] TypeDeCibleCommentaire typeCible, [FromQuery] Guid cibleId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(typeCible, cibleId, ct));

    [HttpPost]
    public async Task<ActionResult<CommentaireDto>> Ajouter(SaisieCommentaireDto dto, CancellationToken ct)
    {
        var commentaire = await orchestrateur.AjouterAsync(dto, ct);
        return Created($"/api/commentaires?typeCible={dto.TypeCible}&cibleId={dto.CibleId}", commentaire);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CommentaireDto>> Modifier(Guid id, ModifierCommentaireDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(id, dto, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Supprimer(Guid id, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(id, ct);
        return NoContent();
    }
}
