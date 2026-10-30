using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Orchestration.Commun;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Commun;

/// <summary>Centre de notifications de l'agent courant (tout agent authentifié) ; la notification d'un autre agent est un 404.</summary>
[ApiController]
[Route("api/notifications")]
public sealed class NotificationsController(NotificationOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageDto<NotificationDto>>> Lister([FromQuery] bool nonLuesSeulement, [FromQuery] int page = 1, [FromQuery] int taille = PageRequete.TailleParDefaut, CancellationToken ct = default) =>
        Ok(await orchestrateur.ListerAsync(nonLuesSeulement, new PageRequete { Page = page, Taille = taille }, ct));

    [HttpGet("compteur")]
    public async Task<ActionResult<CompteurNotificationsDto>> Compter(CancellationToken ct) => Ok(await orchestrateur.CompterAsync(ct));

    [HttpPost("{id:guid}/lue")]
    public async Task<IActionResult> MarquerLue(Guid id, CancellationToken ct)
    {
        await orchestrateur.MarquerLueAsync(id, ct);
        return NoContent();
    }

    [HttpPost("tout-lu")]
    public async Task<IActionResult> MarquerToutLu(CancellationToken ct)
    {
        await orchestrateur.MarquerToutLuAsync(ct);
        return NoContent();
    }

    [HttpGet("preferences")]
    public async Task<ActionResult<IReadOnlyList<PreferenceNotificationDto>>> Preferences(CancellationToken ct) =>
        Ok(await orchestrateur.ListerPreferencesAsync(ct));

    [HttpPut("preferences/{type}")]
    public async Task<IActionResult> DefinirPreference(string type, ModifierPreferenceNotificationDto dto, CancellationToken ct)
    {
        await orchestrateur.DefinirPreferenceAsync(type, dto, ct);
        return NoContent();
    }
}
