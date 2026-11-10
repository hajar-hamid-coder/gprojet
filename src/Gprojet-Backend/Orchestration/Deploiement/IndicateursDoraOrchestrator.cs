using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Mapping.Deploiement;
using Gprojet.Backend.Repositories.Deploiement;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Deploiement;

namespace Gprojet.Backend.Orchestration.Deploiement;

/// <summary>
/// Indicateurs DORA d'un environnement d'un projet (lecture seule). Projet hors périmètre ou environnement d'un autre projet : 404 ; sans environnement précisé,
/// l'environnement PROD du projet. Choix : un projet à la fois (pas d'agrégat hiérarchique).
/// </summary>
public sealed class IndicateursDoraOrchestrator(IProjetRepository projets, IEnvironnementRepository environnements, IDeploiementRepository deploiements, IPerimetreCourant perimetre, IHorloge horloge)
{
    public const int JoursMax = 365;

    public async Task<IndicateursDoraDto> ObtenirAsync(Guid projetId, Guid? environnementId, int jours, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }

        if (jours is < 1 or > JoursMax)
        {
            throw new RequeteInvalideException($"La fenêtre doit être comprise entre 1 et {JoursMax} jours.");
        }

        var environnement = environnementId is { } id
            ? await environnements.ObtenirAsync(projetId, id, ct)
            : (await environnements.ListerAsync(projetId, ct)).FirstOrDefault(e => e.TypeEnvironnement == TypeEnvironnement.Prod);
        if (environnement is null)
        {
            throw new IntrouvableException("Environnement introuvable.");
        }

        var maintenant = horloge.Maintenant;
        var historique = await deploiements.ListerDepuisAsync(environnement.Id, maintenant.AddDays(-jours), ct);
        return DeploiementMapper.VersDto(CalculateurDora.Calculer(historique, maintenant, jours)) with { EnvironnementId = environnement.Id, EnvironnementNom = environnement.Nom };
    }
}
