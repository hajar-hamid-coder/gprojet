using System.Security.Claims;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Orchestration.Commun;

namespace Gprojet.Backend.Web.Auth;

/// <summary>Identité du propriétaire du jeton (mêmes claims et rôles que sa session, via <see cref="IChargeurIdentite"/>) + id et portée du jeton.</summary>
public sealed class AuthentificateurJeton(JetonOrchestrator jetons, IChargeurIdentite chargeur) : IAuthentificateurJeton
{
    public async Task<ClaimsPrincipal?> AuthentifierAsync(string valeur, CancellationToken ct)
    {
        if (await jetons.AuthentifierAsync(valeur, ct) is not { } jeton)
        {
            return null;
        }

        var identite = await chargeur.ChargerAsync(jeton.Matricule, ct);
        if (identite is null)
        {
            return null;
        }

        return new ClaimsPrincipal(new ClaimsIdentity(
            [.. identite.Claims, new Claim(JetonAuthHandler.ClaimJeton, jeton.JetonId.ToString()), new Claim(JetonAuthHandler.ClaimPortee, jeton.Portee.ToString())],
            JetonAuthHandler.Schema));
    }
}
