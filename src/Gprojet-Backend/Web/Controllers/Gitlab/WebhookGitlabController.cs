using System.Security.Cryptography;
using System.Text;
using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Backend.Infrastructure.Gitlab;
using Gprojet.Backend.Orchestration.Gitlab;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Gprojet.Backend.Web.Controllers.Gitlab;

/// <summary>
/// Webhooks entrants de GitLab (push, merge request, pipeline). Anonyme (pas de session) mais protégé par le jeton secret de l'en-tête
/// <c>X-Gitlab-Token</c>, comparé en temps constant à <c>Gitlab:SecretWebhook</c> (vide = refus). Jeton absent ou faux : 401 ; charge utile
/// de plus de 1 Mo : 413 ; JSON invalide : 400. Réponse 200 avec le résumé des effets.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/webhooks/gitlab")]
public sealed class WebhookGitlabController(WebhookGitlabOrchestrator orchestrateur, IOptions<GitlabOptions> options) : ControllerBase
{
    private const int TailleMax = 1_048_576;

    [HttpPost]
    public async Task<ActionResult<ResumeWebhookGitlabDto>> Recevoir(CancellationToken ct)
    {
        var secret = options.Value.SecretWebhook;
        var jeton = Request.Headers["X-Gitlab-Token"].ToString();
        if (secret.Length == 0 || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(jeton), Encoding.UTF8.GetBytes(secret)))
        {
            return Unauthorized();
        }

        var tampon = new byte[TailleMax + 1];
        var lu = 0;
        int n;
        while (lu < tampon.Length && (n = await Request.Body.ReadAsync(tampon.AsMemory(lu), ct)) > 0)
        {
            lu += n;
        }

        return lu > TailleMax ? StatusCode(StatusCodes.Status413PayloadTooLarge) : Ok(await orchestrateur.TraiterAsync(Encoding.UTF8.GetString(tampon, 0, lu), ct));
    }
}
