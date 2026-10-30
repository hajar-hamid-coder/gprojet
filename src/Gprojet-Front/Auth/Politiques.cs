using Gprojet.Backend.Contracts.Commun;
using Microsoft.AspNetCore.Authorization;

namespace Gprojet.Front.Auth;

/// <summary>Politiques d'affichage du front (le serveur reste l'autorité : masquer un lien ne protège rien).</summary>
public static class Politiques
{
    public static void Enregistrer(AuthorizationOptions options)
    {
        options.AddPolicy(RolesApplication.PolitiquePortefeuilleDirection, p => p.RequireRole(RolesApplication.Directeur));
        options.AddPolicy(RolesApplication.PolitiqueTableauService, p => p.RequireRole(RolesApplication.ChefService));
        options.AddPolicy(RolesApplication.PolitiqueTableauDivision, p => p.RequireRole(RolesApplication.ChefDivision));
        options.AddPolicy(RolesApplication.PolitiqueTableauAgent, p => p.RequireRole(RolesApplication.Agent));
        options.AddPolicy(RolesApplication.PolitiqueAdministration,
            p => p.RequireRole(RolesApplication.Directeur, RolesApplication.ResponsableEntite));
        options.AddPolicy(RolesApplication.PolitiquePeutAffecter,
            p => p.RequireRole(RolesApplication.DroitAffecterDivision, RolesApplication.DroitAffecterService));
        options.AddPolicy(RolesApplication.PolitiquePeutRepondreAffectation,
            p => p.RequireRole(RolesApplication.DroitAffecterService, RolesApplication.DroitGererEquipe));
        options.AddPolicy(RolesApplication.PolitiquePeutCreerProjet, p => p.RequireRole(RolesApplication.DroitCreerProjet));
    }
}
