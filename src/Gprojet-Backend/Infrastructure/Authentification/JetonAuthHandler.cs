using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Gprojet.Backend.Infrastructure.Authentification;

/// <summary>Valide une valeur de jeton d'accès personnel et renvoie l'identité de son propriétaire (claims du jeton compris) ; null si inconnu, révoqué, expiré ou propriétaire inactif.</summary>
public interface IAuthentificateurJeton
{
    Task<ClaimsPrincipal?> AuthentifierAsync(string valeur, CancellationToken ct);
}

/// <summary>
/// Schéma « Jeton » : <c>Authorization: Bearer gpt_…</c>, accepté uniquement sur l'API publique versionnée (<c>/api/v1</c>, voir <see cref="CleApiV1"/>).
/// Les droits sont ceux du propriétaire, relus à chaque requête ; la portée est appliquée par le middleware de portée. Tout échec = 401 identique.
/// </summary>
public sealed class JetonAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, IAuthentificateurJeton authentificateur)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Schema = "Jeton";
    public const string ClaimJeton = "jeton_id";
    public const string ClaimPortee = "jeton_portee";

    /// <summary>Clé de <c>HttpContext.Items</c> posée par la réécriture <c>/api/v1</c> → <c>/api</c>.</summary>
    public const string CleApiV1 = "gp.api-v1";

    /// <summary>Vrai si la requête présente un jeton d'accès personnel (la valeur n'est pas validée ici).</summary>
    public static bool PresenteUnJeton(HttpRequest requete) =>
        requete.Headers.Authorization.ToString().StartsWith("Bearer gpt_", StringComparison.Ordinal);

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!PresenteUnJeton(Request))
        {
            return AuthenticateResult.NoResult();
        }

        if (!Context.Items.ContainsKey(CleApiV1))
        {
            return AuthenticateResult.Fail("Jeton accepté uniquement sur /api/v1.");
        }

        var valeur = Request.Headers.Authorization.ToString()["Bearer ".Length..].Trim();
        var principal = await authentificateur.AuthentifierAsync(valeur, Context.RequestAborted);
        return principal is null
            ? AuthenticateResult.Fail("Jeton invalide, révoqué ou expiré.")
            : AuthenticateResult.Success(new AuthenticationTicket(principal, Schema));
    }
}
