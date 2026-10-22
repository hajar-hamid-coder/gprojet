using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Orchestration.Organisation;

/// <summary>
/// Identité d'un agent au jour de l'horloge : rôle hiérarchique par <see cref="IPerimetreService"/>,
/// RESPONSABLE_ENTITE s'il dirige une entité, DELEGATAIRE s'il a une délégation reçue active.
/// Consommé par l'authentification (Web/Auth) pour poser les claims.
/// </summary>
public sealed class IdentiteOrchestrator(
    IAgentRepository agents, IDelegationRepository delegations, IPerimetreService perimetres, IHorloge horloge)
{
    /// <summary>Agent actif portant ce matricule et ses rôles applicatifs ; null s'il est inconnu, inactif ou supprimé.</summary>
    public async Task<UtilisateurDto?> ChargerAsync(string matricule, CancellationToken ct = default)
    {
        var agent = await agents.ObtenirActifParMatriculeAsync(matricule, ct);
        if (agent is null)
        {
            return null;
        }

        var aujourdhui = horloge.Aujourdhui;
        var roles = new List<string>();
        var perimetre = await perimetres.CalculerAsync(agent.Id, aujourdhui, ct);
        if (perimetre.Role != RoleHierarchique.Agent)
        {
            roles.Add(RolesApplication.ResponsableEntite);
        }

        if (await delegations.ExisteActiveRecueAsync(agent.Id, aujourdhui, ct))
        {
            roles.Add(RolesApplication.Delegataire);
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
            roles.Add(role);
        }

        return new UtilisateurDto(agent.Id, agent.Matricule, agent.EntiteId, [.. roles]);
    }
}
