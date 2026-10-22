using System.Security.Claims;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Orchestration.Organisation;

namespace Gprojet.Backend.Web.Auth;

/// <summary>
/// Identité de développement : claims construits à partir de <see cref="IdentiteOrchestrator"/> (agent actif désigné par son matricule,
/// rôles déduits de l'organigramme). Partagé par le schéma « Dev » (en-tête) et par le login BFF de développement. Remplacé par Keycloak en P18.
/// </summary>
public sealed class ChargeurIdentiteDev(IdentiteOrchestrator identites) : IChargeurIdentite
{
    public async Task<ClaimsPrincipal?> ChargerAsync(string matricule, CancellationToken ct)
    {
        var identite = await identites.ChargerAsync(matricule, ct);
        if (identite is null)
        {
            return null;
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, identite.Id.ToString()),
            new(ClaimTypes.Name, identite.Matricule),
            new(DevAuthHandler.ClaimEntite, identite.EntiteId.ToString()),
        };
        claims.AddRange(identite.Roles.Select(r => new Claim(ClaimTypes.Role, r)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, DevAuthHandler.Schema));
    }
}
