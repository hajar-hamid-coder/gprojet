using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Services.Projets;

public sealed class ProjetService(
    IProjetRepository projets,
    ITypeProjetRepository types,
    IDroitsService droits,
    IGenerateurCode generateur) : IProjetService
{
    public async Task<Projet> CreerAsync(Projet saisie, Guid createurId, Guid? entiteId, DateOnly jour, CancellationToken ct = default)
    {
        var entite = Choisir(await droits.EntitesAutoriseesAsync(createurId, DroitDelegable.CreerProjet, jour, ct), entiteId);
        var type = await types.GetByIdAsync(saisie.TypeProjetId, ct) ?? throw new RequeteInvalideException("Type de projet inconnu.");
        if (!type.Actif)
        {
            throw new RegleMetierException("Ce type de projet est désactivé : il ne peut plus servir à créer un projet.");
        }

        saisie.Code = await generateur.ProchainCodeAsync(await projets.ObtenirPrefixeCodeAsync(ct), ct);
        saisie.CreateurId = createurId;
        saisie.EntiteCreatriceId = entite.Id;
        saisie.CheminEntite = entite.Chemin;
        saisie.ChefProjetId = null;
        // H-071 : BROUILLON n'est qu'un état transitoire ; un service porte directement, une direction ou une division doit affecter.
        if (entite.Niveau == NiveauEntite.Service)
        {
            saisie.Statut = StatutProjet.EnCours;
            saisie.EntitePorteuseId = entite.Id;
        }
        else
        {
            saisie.Statut = StatutProjet.EnAffectation;
            saisie.EntitePorteuseId = null;
        }

        foreach (var modele in await types.ListerModelesAsync(type.Id, ct))
        {
            saisie.Phases.Add(new Phase
            {
                Ordre = modele.Ordre,
                Nom = modele.Nom,
                Objectif = modele.Objectif,
                CriteresEntree = modele.CriteresEntree,
                CriteresSortie = modele.CriteresSortie,
                ModeEnchainement = modele.ModeEnchainement,
                PctMinChevauchement = modele.PctMinChevauchement,
            });
        }

        projets.Ajouter(saisie);
        return saisie;
    }

    private static EntiteOrganisationnelle Choisir(IReadOnlyList<EntiteOrganisationnelle> autorisees, Guid? entiteId)
    {
        if (autorisees.Count == 0)
        {
            throw new AccesRefuseException("Seuls les chefs et leurs délégataires (droit de création) créent des projets.");
        }

        if (entiteId is null)
        {
            return autorisees.Count == 1
                ? autorisees[0]
                : throw new RequeteInvalideException("Précisez l'entité au nom de laquelle le projet est créé.");
        }

        return autorisees.FirstOrDefault(e => e.Id == entiteId)
               ?? throw new AccesRefuseException("Vous ne pouvez pas créer de projet au nom de cette entité.");
    }
}
