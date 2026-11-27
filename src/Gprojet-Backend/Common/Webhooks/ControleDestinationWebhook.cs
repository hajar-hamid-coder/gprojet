using System.Net;
using System.Net.Sockets;

namespace Gprojet.Backend.Common.Webhooks;

/// <summary>
/// Garde SSRF des webhooks sortants : seules les adresses publiques sont joignables. Refusés : loopback, réseaux privés, lien local
/// (dont les métadonnées cloud 169.254.169.254), CGNAT, multicast, adresses réservées et leurs formes IPv4-mappées IPv6.
/// Appliquée à la saisie (<see cref="UrlAcceptable"/>) puis à chaque connexion sur l'adresse réellement résolue (anti DNS rebinding).
/// </summary>
public static class ControleDestinationWebhook
{
    public static bool UrlAcceptable(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length > 0)
        {
            return false;
        }

        var hote = uri.IdnHost.TrimEnd('.').ToLowerInvariant();
        if (hote.Length == 0 || hote == "localhost" || hote.EndsWith(".localhost", StringComparison.Ordinal) || hote.EndsWith(".local", StringComparison.Ordinal)
            || hote.EndsWith(".internal", StringComparison.Ordinal) || !hote.Contains('.') && uri.HostNameType == UriHostNameType.Dns)
        {
            return false;
        }

        return !IPAddress.TryParse(uri.Host, out var ip) || EstPublique(ip);
    }

    public static bool EstPublique(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
        {
            ip = ip.MapToIPv4();
        }

        if (IPAddress.IsLoopback(ip))
        {
            return false;
        }

        var o = ip.GetAddressBytes();
        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            return !(o[0] is 0 or 10 or 127 || o[0] >= 224
                     || o[0] == 100 && o[1] is >= 64 and <= 127
                     || o[0] == 169 && o[1] == 254
                     || o[0] == 172 && o[1] is >= 16 and <= 31
                     || o[0] == 192 && (o[1] == 168 || o[1] == 0 && o[2] == 0)
                     || o[0] == 198 && o[1] is 18 or 19);
        }

        return ip.AddressFamily == AddressFamily.InterNetworkV6
               && !(ip.Equals(IPAddress.IPv6Any) || ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast || (o[0] & 0xFE) == 0xFC);
    }
}
