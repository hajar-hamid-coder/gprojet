using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Deploiement;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Deploiement;

public sealed class EnvironnementService(IEnvironnementRepository environnements, ISuiviProjetService suivi) : IEnvironnementService
{
    public async Task CreerAsync(Projet projet, Environnement saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ControlerAsync(projet, saisie, null, acteurId, jour, ct);
        saisie.ProjetId = projet.Id;
        environnements.Ajouter(saisie);
    }

    public async Task ModifierAsync(Projet projet, Environnement existant, Environnement saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ControlerAsync(projet, saisie, existant.Id, acteurId, jour, ct);
        existant.TypeEnvironnement = saisie.TypeEnvironnement;
        existant.Nom = saisie.Nom;
        existant.Url = saisie.Url;
        existant.Serveurs = saisie.Serveurs;
        existant.ResponsableId = saisie.ResponsableId;
    }

    public async Task SupprimerAsync(Projet projet, Environnement environnement, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        environnements.Supprimer(environnement);
    }

    public Task ExigerDroitSondeAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default) =>
        suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);

    private async Task ControlerAsync(Projet projet, Environnement saisie, Guid? sauf, Guid acteurId, DateOnly jour, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        await suivi.ExigerResponsableAdmissibleAsync(projet, saisie.ResponsableId, jour, ct);
        if (await environnements.ExisteTypeAsync(projet.Id, saisie.TypeEnvironnement, sauf, ct))
        {
            throw new ConflitException("Ce projet a déjà un environnement de ce type.");
        }
    }
}
