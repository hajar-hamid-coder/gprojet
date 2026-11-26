using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Securite;
using Gprojet.Backend.Orchestration.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Securite;

/// <summary>Menaces STRIDE d'un projet, liées à un diagramme d'architecture, avec analyse de risques (probabilité x impact). Projet hors périmètre : 404 ; observateur : 403.</summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/menaces")]
public sealed class MenacesController(MenaceOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MenaceDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpPost]
    public async Task<ActionResult<MenaceDto>> Creer(Guid projetId, SaisieMenaceDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.CreerAsync(projetId, dto, ct));

    [HttpPut("{menaceId:guid}")]
    public async Task<ActionResult<MenaceDto>> Modifier(Guid projetId, Guid menaceId, SaisieMenaceDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, menaceId, dto, ct));
}
