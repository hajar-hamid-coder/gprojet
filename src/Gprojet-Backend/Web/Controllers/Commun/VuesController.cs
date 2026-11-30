using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Commun;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Commun;

/// <summary>
/// Vues enregistrées et filtres avancés. Les résultats d'une vue sont toujours ceux du périmètre de l'agent qui la lit ;
/// une vue d'autrui qu'on ne voit pas est introuvable (404), une vue visible d'autrui ne se modifie pas (403).
/// </summary>
[ApiController]
[Route("api/vues")]
public sealed class VuesController(VueOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<VueDto>>> Lister([FromQuery] CibleDeVue? cible, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(cible, ct));

    [HttpPost]
    public async Task<ActionResult<VueDto>> Creer(SaisieVueDto dto, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await orchestrateur.CreerAsync(dto, ct));

    [HttpPut("{vueId:guid}")]
    public async Task<ActionResult<VueDto>> Modifier(Guid vueId, SaisieVueDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(vueId, dto, ct));

    [HttpDelete("{vueId:guid}")]
    public async Task<IActionResult> Supprimer(Guid vueId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(vueId, ct);
        return NoContent();
    }

    [HttpGet("{vueId:guid}/resultats")]
    public async Task<ActionResult<IReadOnlyList<LigneVueDto>>> Resultats(Guid vueId, CancellationToken ct) =>
        Ok(await orchestrateur.ExecuterVueAsync(vueId, ct));

    /// <summary>Champs filtrables de la cible (aide à la saisie).</summary>
    [HttpGet("champs")]
    public ActionResult<IReadOnlyList<ChampVueDto>> Champs([FromQuery] CibleDeVue cible) => Ok(VueOrchestrator.Champs(cible));

    /// <summary>Analyse seule : 200 avec <c>valide</c> et, si invalide, le message et la position.</summary>
    [HttpPost("analyse")]
    public ActionResult<AnalyseRequeteDto> Analyser(SaisieRequeteDto dto) => Ok(orchestrateur.Analyser(dto));

    /// <summary>Exécute un filtre sans l'enregistrer (requête invalide : 400 avec position).</summary>
    [HttpPost("executer")]
    public async Task<ActionResult<IReadOnlyList<LigneVueDto>>> Executer(SaisieRequeteDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ExecuterRequeteAsync(dto, ct));
}
