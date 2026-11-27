using System.Security.Cryptography;
using System.Text;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Repositories.Commun;

namespace Gprojet.Backend.Services.Commun;

public sealed class JetonService(IJetonRepository jetons) : IJetonService
{
    public const string Marque = "gpt_";

    public async Task<string> CreerAsync(JetonAcces jeton, int joursValidite, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        if (await jetons.CompterActifsAsync(jeton.AgentId, maintenant, ct) >= LimitesApiPublique.JetonsActifsMax)
        {
            throw new RegleMetierException($"Au plus {LimitesApiPublique.JetonsActifsMax} jetons actifs par agent : révoquez-en un.");
        }

        var valeur = Marque + Base64Url(RandomNumberGenerator.GetBytes(32));
        jeton.Prefixe = valeur[..12];
        jeton.Empreinte = Empreinte(valeur);
        jeton.ExpireLe = maintenant.AddDays(joursValidite);
        jetons.Ajouter(jeton);
        return valeur;
    }

    public void Revoquer(JetonAcces jeton, DateTimeOffset maintenant) => jeton.RevoqueLe ??= maintenant;

    public async Task<JetonAcces?> VerifierAsync(string valeur, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        if (!valeur.StartsWith(Marque, StringComparison.Ordinal) || valeur.Length > 100)
        {
            return null;
        }

        var empreinte = Empreinte(valeur);
        var jeton = await jetons.ObtenirParEmpreinteAsync(empreinte, ct);
        // La recherche par empreinte suffit déjà (aucune comparaison de secret en clair) ; la comparaison en temps constant est la ceinture.
        return jeton is not null && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(jeton.Empreinte), Encoding.ASCII.GetBytes(empreinte))
            && jeton.RevoqueLe is null && jeton.ExpireLe > maintenant
            ? jeton
            : null;
    }

    public static string Empreinte(string valeur) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(valeur)));

    internal static string Base64Url(byte[] octets) => Convert.ToBase64String(octets).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
