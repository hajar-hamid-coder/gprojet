using Gprojet.Backend.Common;
using Gprojet.Backend.Repositories.Organisation;

namespace Gprojet.Backend.Services.Organisation;

public sealed class DroitsService(IEntiteOrganisationnelleRepository entites, IDelegationRepository delegations) : IDroitsService
{
    public async Task<bool> PeutAsync(Guid agentId, DroitDelegable droit, string cheminEntite, DateOnly jour, CancellationToken ct = default)
    {
        var dirigee = await entites.ObtenirDirigeeAsync(agentId, ct);
        if (dirigee is not null && Couvre(dirigee.Chemin, cheminEntite))
        {
            return true;
        }

        var recues = await delegations.ListerActivesRecuesAsync(agentId, jour, ct);
        return recues.Any(d => Couvre(d.Entite.Chemin, cheminEntite) && droit switch
        {
            DroitDelegable.CreerProjet => d.PeutCreerProjet,
            DroitDelegable.Affecter => d.PeutAffecter,
            DroitDelegable.Valider => d.PeutValider,
            _ => false,
        });
    }

    private static bool Couvre(string racine, string chemin) => new Perimetre(Guid.Empty, RoleHierarchique.Agent, [racine], default).Contient(chemin);
}
