using System.Net;
using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Gprojet.Backend.Common.Webhooks;
using Gprojet.Backend.Services.Commun;

namespace Gprojet.Backend.Tests.Unitaires.Commun;

/// <summary>Briques de l'API publique (P16-T05) sans base : signature HMAC des webhooks, garde SSRF, empreinte des jetons.</summary>
[Trait("Category", "Unitaire")]
public sealed class ApiPubliqueUnitairesTests
{
    private static readonly DateTimeOffset T = new(2032, 5, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Signature_est_le_HMAC_SHA256_de_horodatage_point_corps_recalculable_par_le_destinataire()
    {
        const string secret = "whsec_exemple";
        const string corps = """{"evenement":"TICKET_CREE"}""";
        var entete = SignatureWebhook.Signer(secret, T, corps);

        // Calcul indépendant, tel que la documentation le décrit au destinataire.
        var t = T.ToUnixTimeSeconds();
        var attendu = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{t}.{corps}"))).ToLowerInvariant();
        entete.Should().Be($"t={t},v1={attendu}");

        SignatureWebhook.Verifier(secret, entete, corps, T.AddMinutes(1)).Should().BeTrue();
        SignatureWebhook.Verifier("autre", entete, corps, T).Should().BeFalse();
        SignatureWebhook.Verifier(secret, entete, corps + "x", T).Should().BeFalse();
        SignatureWebhook.Verifier(secret, entete, corps, T.AddMinutes(6)).Should().BeFalse("rejeu d'un message trop ancien");
        SignatureWebhook.Verifier(secret, null, corps, T).Should().BeFalse();
        SignatureWebhook.Verifier(secret, "n'importe quoi", corps, T).Should().BeFalse();
    }

    [Theory]
    [InlineData("https://hooks.exemple.ma/gp", true)]
    [InlineData("https://8.8.8.8/x", true)]
    [InlineData("http://hooks.exemple.ma/gp", false)]
    [InlineData("https://localhost/x", false)]
    [InlineData("https://app.localhost/x", false)]
    [InlineData("https://serveur/x", false)]
    [InlineData("https://service.internal/x", false)]
    [InlineData("https://imprimante.local/x", false)]
    [InlineData("https://127.0.0.1/x", false)]
    [InlineData("https://127.1.2.3/x", false)]
    [InlineData("https://10.1.2.3/x", false)]
    [InlineData("https://172.16.0.1/x", false)]
    [InlineData("https://172.32.0.1/x", true)]
    [InlineData("https://192.168.0.1/x", false)]
    [InlineData("https://169.254.169.254/latest/meta-data", false)]
    [InlineData("https://100.64.0.1/x", false)]
    [InlineData("https://0.0.0.0/x", false)]
    [InlineData("https://[::1]/x", false)]
    [InlineData("https://[fe80::1]/x", false)]
    [InlineData("https://[fd00::1]/x", false)]
    [InlineData("https://[::ffff:127.0.0.1]/x", false)]
    [InlineData("https://[::ffff:169.254.169.254]/x", false)]
    [InlineData("https://utilisateur:mdp@hooks.exemple.ma/x", false)]
    [InlineData("pas une url", false)]
    public void Destination_acceptee_seulement_si_https_vers_une_adresse_publique(string url, bool attendu) =>
        ControleDestinationWebhook.UrlAcceptable(url).Should().Be(attendu);

    [Fact]
    public void Adresse_resolue_non_publique_est_refusee_meme_si_le_nom_semblait_public()
    {
        ControleDestinationWebhook.EstPublique(IPAddress.Parse("93.184.216.34")).Should().BeTrue();
        ControleDestinationWebhook.EstPublique(IPAddress.Parse("2606:2800:220:1:248:1893:25c8:1946")).Should().BeTrue();
        ControleDestinationWebhook.EstPublique(IPAddress.Parse("10.0.0.1")).Should().BeFalse();
        ControleDestinationWebhook.EstPublique(IPAddress.Loopback).Should().BeFalse();
        ControleDestinationWebhook.EstPublique(IPAddress.IPv6Loopback).Should().BeFalse();
    }

    [Fact]
    public void Empreinte_est_le_SHA256_hexadecimal_de_la_valeur()
    {
        JetonService.Empreinte("gpt_abc").Should().Be(Convert.ToHexString(SHA256.HashData("gpt_abc"u8.ToArray())).ToLowerInvariant());
        JetonService.Empreinte("gpt_abc").Should().NotBe(JetonService.Empreinte("gpt_abd"));
    }
}
