using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Orchestration.Temps;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Temps;

/// <summary>Feuille de temps de l'agent courant et ses saisies (aucun accès à celles d'autrui). Tout utilisateur authentifié.</summary>
[ApiController]
[Route("api/temps")]
public sealed class FeuillesTempsController(FeuilleTempsOrchestrator orchestrateur) : ControllerBase
{
    /// <summary>Feuille de la semaine contenant <paramref name="semaine"/> ; brouillon vide (sans identifiant) si elle n'existe pas encore.</summary>
    [HttpGet("feuilles/{semaine}")]
    public async Task<ActionResult<FeuilleTempsDto>> Obtenir(DateOnly semaine, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(semaine, ct));

    /// <summary>Soumet la feuille de la semaine contenant <paramref name="semaine"/> à son valideur.</summary>
    [HttpPost("feuilles/{semaine}/soumission")]
    public async Task<ActionResult<FeuilleTempsDto>> Soumettre(DateOnly semaine, CancellationToken ct) =>
        Ok(await orchestrateur.SoumettreAsync(semaine, ct));

    [HttpPost("saisies")]
    public async Task<ActionResult<SaisieTempsDto>> Creer(SaisirTempsDto dto, CancellationToken ct)
    {
        var cree = await orchestrateur.CreerAsync(dto, ct);
        return Created($"/api/temps/saisies/{cree.Id}", cree);
    }

    [HttpPut("saisies/{id:guid}")]
    public async Task<ActionResult<SaisieTempsDto>> Modifier(Guid id, SaisirTempsDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(id, dto, ct));

    [HttpDelete("saisies/{id:guid}")]
    public async Task<IActionResult> Supprimer(Guid id, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(id, ct);
        return NoContent();
    }
}
