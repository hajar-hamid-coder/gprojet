using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Commun;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Commun;

/// <summary>
/// Webhooks sortants d'un projet. Projet hors périmètre ou webhook d'un autre projet : 404 ; gestion réservée au chef de projet et au chef de l'entité
/// détentrice : 403 sinon. Le secret de signature n'est renvoyé qu'à la création (201) ; un jeton de portée lecture ne peut pas écrire (403).
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/webhooks")]
public sealed class WebhooksController(WebhookOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WebhookDto>>> Lister(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(projetId, ct));

    [HttpPost]
    public async Task<ActionResult<WebhookCreeDto>> Creer(Guid projetId, SaisieWebhookDto dto, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await orchestrateur.CreerAsync(projetId, dto, ct));

    [HttpPut("{webhookId:guid}")]
    public async Task<ActionResult<WebhookDto>> Modifier(Guid projetId, Guid webhookId, SaisieWebhookDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, webhookId, dto, ct));

    [HttpDelete("{webhookId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid webhookId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, webhookId, ct);
        return NoContent();
    }
}
