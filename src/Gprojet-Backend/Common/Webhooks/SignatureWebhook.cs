using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Gprojet.Backend.Common.Webhooks;

/// <summary>
/// Signature des webhooks sortants : en-tête <c>X-Gp-Signature: t=&lt;secondes Unix&gt;,v1=&lt;hex&gt;</c> avec
/// <c>v1 = HMAC-SHA256(secret, "&lt;t&gt;.&lt;corps&gt;")</c> en hexadécimal minuscule. Le destinataire recalcule la même chose sur le corps reçu
/// (octets exacts) et rejette un horodatage trop ancien (rejeu) ; <see cref="Verifier"/> fait exactement cela.
/// </summary>
public static class SignatureWebhook
{
    public const string EnTete = "X-Gp-Signature";

    public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    public static string Signer(string secret, DateTimeOffset instant, string corps)
    {
        var t = instant.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        return $"t={t},v1={Calculer(secret, t, corps)}";
    }

    public static bool Verifier(string secret, string? enTete, string corps, DateTimeOffset maintenant)
    {
        if (enTete is null)
        {
            return false;
        }

        string? t = null, v1 = null;
        foreach (var partie in enTete.Split(','))
        {
            var cle = partie.Split('=', 2);
            if (cle.Length == 2)
            {
                (t, v1) = cle[0].Trim() switch { "t" => (cle[1], v1), "v1" => (t, cle[1]), _ => (t, v1) };
            }
        }

        if (!long.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var secondes) || v1 is null
            || (maintenant - DateTimeOffset.FromUnixTimeSeconds(secondes)).Duration() > Tolerance)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Calculer(secret, t!, corps)), Encoding.ASCII.GetBytes(v1));
    }

    private static string Calculer(string secret, string t, string corps) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{t}.{corps}")));
}
