using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Gprojet.Backend.Common;
using Microsoft.Extensions.Options;

namespace Gprojet.Backend.Infrastructure.Deploiement;

/// <summary>
/// Sonde HTTP protégée contre le SSRF (l'URL est saisie par un utilisateur, la requête part du serveur) : http/https seulement,
/// pas de redirection, DNS résolu puis adresse effectivement connectée contrôlée (<see cref="CreerHandler"/>), corps jamais lu, aucun en-tête d'authentification.
/// Les adresses privées RFC1918 restent autorisées (réseau interne de l'État, H-sonde).
/// </summary>
public sealed class SondeSante : ISondeSante
{
    private readonly HttpClient _http;
    private readonly IHorloge _horloge;

    public SondeSante(HttpClient http, IOptions<DeploiementOptions> options, IHorloge horloge)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.Value.TimeoutSondeSecondes));
        _horloge = horloge;
    }

    public static SocketsHttpHandler CreerHandler(DeploiementOptions options) => new()
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        UseCookies = false,
        MaxResponseHeadersLength = 16, // Ko
        ConnectCallback = async (contexte, ct) =>
        {
            var adresses = await Dns.GetHostAddressesAsync(contexte.DnsEndPoint.Host, ct);
            var autorisees = adresses.Where(a => !EstInterdite(a, options.AutoriserHotesLocaux)).ToArray();
            if (autorisees.Length == 0)
            {
                throw new HttpRequestException("Cible non autorisée.");
            }

            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(autorisees, contexte.DnsEndPoint.Port, ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        },
    };

    /// <summary>Loopback, lien local (dont métadonnées cloud 169.254.169.254), non spécifiée, multicast, diffusion : interdits (sauf hôtes locaux autorisés pour loopback et lien local).</summary>
    public static bool EstInterdite(IPAddress adresse, bool autoriserLocaux)
    {
        if (adresse.IsIPv4MappedToIPv6)
        {
            adresse = adresse.MapToIPv4();
        }

        var local = IPAddress.IsLoopback(adresse) || adresse.IsIPv6LinkLocal || EstLienLocalV4(adresse);
        if (local && autoriserLocaux)
        {
            return false;
        }

        return local || adresse.Equals(IPAddress.Any) || adresse.Equals(IPAddress.IPv6Any) || adresse.Equals(IPAddress.Broadcast)
               || adresse.IsIPv6Multicast || EstMulticastOuReserveV4(adresse) || adresse.ToString().StartsWith("fd00:ec2:", StringComparison.OrdinalIgnoreCase);
    }

    private static bool EstLienLocalV4(IPAddress a) => a.AddressFamily == AddressFamily.InterNetwork && a.GetAddressBytes() is [169, 254, ..];

    private static bool EstMulticastOuReserveV4(IPAddress a) =>
        a.AddressFamily == AddressFamily.InterNetwork && a.GetAddressBytes() is [0, ..] or [>= 224, ..];

    public async Task<ResultatSonde> SonderAsync(string urlEnvironnement, CancellationToken ct = default)
    {
        var debut = Stopwatch.GetTimestamp();
        ResultatSonde Ko(string motif, int? code = null) =>
            new(false, code, (int)Stopwatch.GetElapsedTime(debut).TotalMilliseconds, _horloge.Maintenant, motif);

        if (!Uri.TryCreate(urlEnvironnement, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.UserInfo.Length > 0)
        {
            return Ko("URL non autorisée.");
        }

        var cible = new UriBuilder(uri) { Query = "", Fragment = "", Path = uri.AbsolutePath.TrimEnd('/') + "/health" }.Uri;
        try
        {
            using var requete = new HttpRequestMessage(HttpMethod.Get, cible);
            using var reponse = await _http.SendAsync(requete, HttpCompletionOption.ResponseHeadersRead, ct);
            var code = (int)reponse.StatusCode;
            return reponse.IsSuccessStatusCode
                ? new ResultatSonde(true, code, (int)Stopwatch.GetElapsedTime(debut).TotalMilliseconds, _horloge.Maintenant)
                : Ko(code is >= 300 and < 400 ? "Redirection non suivie." : "Code HTTP en erreur.", code);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Ko("Délai dépassé.");
        }
        catch (HttpRequestException)
        {
            return Ko("Environnement injoignable ou cible non autorisée.");
        }
    }
}
