using System.Security.Claims;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Services.Organisation;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Infrastructure.Authentification;

/// <summary>
/// Identité de développement : agent actif désigné par son matricule, rôles déduits de l'organigramme
/// (rôle hiérarchique par <see cref="IPerimetreService"/>, RESPONSABLE_ENTITE et DELEGATAIRE par requêtes d'existence).
/// Partagé par le schéma « Dev » (en-tête) et par le login BFF de développement. Remplacé par Keycloak en P18.
/// </summary>
public sealed class ChargeurIdentiteDev(GpDbContext db, IHorloge horloge, IPerimetreService perimetres) : IChargeurIdentite
{
    public async Task<ClaimsPrincipal?> ChargerAsync(string matricule, CancellationToken ct)
    {
        var agent = await db.Set<Agent>().AsNoTracking()
            .Where(a => a.Matricule == matricule && a.Actif)
            .Select(a => new { a.Id, a.Matricule, a.EntiteId })
            .FirstOrDefaultAsync(ct);
        if (agent is null)
        {
            return null;
        }

        var aujourdhui = horloge.Aujourdhui;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, agent.Id.ToString()),
            new(ClaimTypes.Name, agent.Matricule),
            new(DevAuthHandler.ClaimEntite, agent.EntiteId.ToString()),
        };
        var perimetre = await perimetres.CalculerAsync(agent.Id, aujourdhui, ct);
        if (perimetre.Role != RoleHierarchique.Agent)
        {
            claims.Add(new Claim(ClaimTypes.Role, RolesApplication.ResponsableEntite));
        }

        // Mêmes conditions que le périmètre : entité active et délégant toujours responsable.
        if (await db.Set<Delegation>().AnyAsync(d => d.DelegataireId == agent.Id && d.DateDebut <= aujourdhui && d.DateFin >= aujourdhui
                && d.Entite.Actif && d.Entite.ResponsableId == d.DelegantId, ct))
        {
            claims.Add(new Claim(ClaimTypes.Role, RolesApplication.Delegataire));
        }

        var role = perimetre.Role switch
        {
            RoleHierarchique.Directeur => RolesApplication.Directeur,
            RoleHierarchique.ChefDivision => RolesApplication.ChefDivision,
            RoleHierarchique.ChefService => RolesApplication.ChefService,
            _ => null,
        };
        if (role is not null)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, DevAuthHandler.Schema));
    }
}
