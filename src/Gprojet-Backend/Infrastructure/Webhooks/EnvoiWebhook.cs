using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Webhooks;

namespace Gprojet.Backend.Infrastructure.Webhooks;

/// <summary>
/// POST JSON signé (<see cref="SignatureWebhook"/>) vers le destinataire. Le client n'a ni redirection ni délai long
/// (<see cref="CreerHandler"/>) ; ni l'URL complète (elle peut porter un jeton), ni le secret ne sont journalisés : seuls l'identifiant du webhook et le code HTTP le sont.
/// </summary>
public sealed partial class EnvoiWebhook(HttpClient client, IHorloge horloge, ILogger<EnvoiWebhook> journal) : IEnvoiWebhook
{
    public static readonly TimeSpan Delai = TimeSpan.FromSeconds(5);

    /// <summary>Handler de production : pas de redirection suivie, et chaque connexion est refusée si une adresse résolue n'est pas publique (SSRF, DNS rebinding).</summary>
    public static SocketsHttpHandler CreerHandler() => new()
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        ConnectTimeout = Delai,
        ConnectCallback = async (contexte, ct) =>
        {
            var adresses = await Dns.GetHostAddressesAsync(contexte.DnsEndPoint.Host, ct);
            if (adresses.Length == 0 || !adresses.All(ControleDestinationWebhook.EstPublique))
            {
                throw new HttpRequestException("Destination refusée : adresse non publique.");
            }

            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(adresses, contexte.DnsEndPoint.Port, ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        },
    };

    public async Task<bool> EnvoyerAsync(LivraisonWebhook livraison, CancellationToken ct = default)
    {
        if (!ControleDestinationWebhook.UrlAcceptable(livraison.Url))
        {
            Refus(journal, livraison.WebhookId);
            return false;
        }

        using var requete = new HttpRequestMessage(HttpMethod.Post, livraison.Url)
        {
            Content = new StringContent(livraison.Corps, new UTF8Encoding(false), new MediaTypeHeaderValue("application/json")),
        };
        requete.Headers.Add(SignatureWebhook.EnTete, SignatureWebhook.Signer(livraison.Secret, horloge.Maintenant, livraison.Corps));
        requete.Headers.Add("X-Gp-Event", livraison.Evenement);
        requete.Headers.Add("X-Gp-Delivery", livraison.Id.ToString());
        try
        {
            using var reponse = await client.SendAsync(requete, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!reponse.IsSuccessStatusCode)
            {
                Echec(journal, livraison.WebhookId, (int)reponse.StatusCode);
            }

            return reponse.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            Echec(journal, livraison.WebhookId, 0);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Webhook {WebhookId} : échec de livraison (HTTP {Statut}, 0 = injoignable ou délai dépassé).")]
    private static partial void Echec(ILogger journal, Guid webhookId, int statut);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Webhook {WebhookId} : destination refusée (URL non publique).")]
    private static partial void Refus(ILogger journal, Guid webhookId);
}
