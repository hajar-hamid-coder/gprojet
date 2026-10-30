using System.Globalization;
using System.Net;
using System.Text;
using Gprojet.Backend.Common;
using Gprojet.Backend.Services.Commun;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>
/// Résumé quotidien : un courriel par agent actif ayant des notifications non lues (types désactivés exclus).
/// Un échec pour un agent n'arrête pas les autres.
/// </summary>
public sealed partial class ResumeNotificationsOrchestrator(INotificationService service, IEnvoiCourriel courriel, ILogger<ResumeNotificationsOrchestrator> journal)
{
    private const int MaxLignes = 20;

    /// <summary>Envoie les résumés et renvoie le nombre de courriels partis.</summary>
    public async Task<int> EnvoyerAsync(CancellationToken ct = default)
    {
        var envoyes = 0;
        foreach (var resume in await service.ComposerResumesAsync(ct))
        {
            try
            {
                await courriel.EnvoyerAsync(
                    new CourrielSortant(resume.Destinataire.Email, $"Vos notifications non lues ({resume.Notifications.Count})", Html(resume), []), ct);
                envoyes++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Echec(journal, resume.Destinataire.Id, ex.GetType().Name);
            }
        }

        return envoyes;
    }

    private static string Html(ResumeNotifications r)
    {
        var h = new StringBuilder().Append(CultureInfo.InvariantCulture, $"<p>Bonjour {WebUtility.HtmlEncode(r.Destinataire.Prenom)}, vous avez {r.Notifications.Count} notification(s) non lue(s).</p><ul>");
        foreach (var n in r.Notifications.Take(MaxLignes))
        {
            h.Append(CultureInfo.InvariantCulture, $"<li><strong>{WebUtility.HtmlEncode(n.Titre)}</strong>");
            if (n.Message is { Length: > 0 })
            {
                h.Append(" - ").Append(WebUtility.HtmlEncode(n.Message));
            }

            h.Append("</li>");
        }

        h.Append("</ul>");
        if (r.Notifications.Count > MaxLignes)
        {
            h.Append(CultureInfo.InvariantCulture, $"<p>et {r.Notifications.Count - MaxLignes} autre(s) dans le centre de notifications.</p>");
        }

        return h.ToString();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Résumé de notifications non envoyé à l'agent {AgentId} ({TypeErreur}).")]
    private static partial void Echec(ILogger journal, Guid agentId, string typeErreur);
}
