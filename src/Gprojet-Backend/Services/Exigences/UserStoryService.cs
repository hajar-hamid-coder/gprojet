using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Exigences;

public sealed class UserStoryService(IUserStoryRepository stories, IExigenceRepository exigences, ISuiviProjetService suivi) : IUserStoryService
{
    public async Task AjouterAsync(Projet projet, UserStory saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        await ExigerExigenceDuProjetAsync(projet, saisie.ExigenceId, ct);
        saisie.ProjetId = projet.Id;
        saisie.Numero = await stories.ProchainNumeroAsync(projet.Id, ct);
        stories.Ajouter(saisie);
    }

    public async Task ModifierAsync(Projet projet, UserStory existante, UserStory saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (saisie.ExigenceId != existante.ExigenceId)
        {
            await ExigerExigenceDuProjetAsync(projet, saisie.ExigenceId, ct);
        }

        existante.ExigenceId = saisie.ExigenceId;
        existante.EnTantQue = saisie.EnTantQue;
        existante.JeVeux = saisie.JeVeux;
        existante.AfinDe = saisie.AfinDe;
        existante.Priorite = saisie.Priorite;
        existante.Statut = saisie.Statut;
    }

    public async Task SupprimerAsync(Projet projet, UserStory story, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        stories.Supprimer(story);
    }

    public async Task AjouterCritereAsync(Projet projet, UserStory story, CritereAcceptation saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var existants = await stories.CompterCriteresAsync(story.Id, ct);
        if (existants >= IUserStoryService.MaxCriteres)
        {
            throw new RegleMetierException($"Une user story porte au plus {IUserStoryService.MaxCriteres} critères d'acceptation.");
        }

        saisie.UserStoryId = story.Id;
        saisie.Ordre = (short)(existants + 1);
        stories.AjouterCritere(saisie);
    }

    public async Task ModifierCritereAsync(Projet projet, CritereAcceptation existant, CritereAcceptation saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        existant.EtantDonne = saisie.EtantDonne;
        existant.Quand = saisie.Quand;
        existant.Alors = saisie.Alors;
    }

    public async Task SupprimerCritereAsync(Projet projet, CritereAcceptation critere, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        stories.SupprimerCritere(critere);
    }

    private async Task ExigerExigenceDuProjetAsync(Projet projet, Guid? exigenceId, CancellationToken ct)
    {
        if (exigenceId is not { } id)
        {
            return;
        }

        var exigence = await exigences.ObtenirAsync(projet.Id, id, ct);
        if (exigence is null || !exigence.EstCourante)
        {
            throw new RegleMetierException("L'exigence liée doit être une exigence courante du même projet.");
        }
    }
}
