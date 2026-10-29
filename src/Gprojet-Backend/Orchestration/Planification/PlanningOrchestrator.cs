using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Mapping.Planification;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Planification.Evenements;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>
/// Planning du projet (chemin critique, H-099). Projet hors périmètre de lecture = 404 ; recalcul : écriture des tâches (403 / 422),
/// sous le verrou du projet ; un recul de la fin prévue publie <see cref="FinProjetGlissee"/> après validation de la transaction.
/// </summary>
public sealed class PlanningOrchestrator(
    ITacheRepository taches,
    IProjetRepository projets,
    IPlanningService service,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IPublicateurEvenements evenements)
{
    public async Task<IReadOnlyList<PlanningTacheDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }

        return [.. (await taches.ListerAsync(projetId, ct)).Select(TacheMapper.VersPlanningDto)];
    }

    public async Task<IReadOnlyList<PlanningTacheDto>> RecalculerAsync(Guid projetId, CancellationToken ct = default)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        FinProjetGlissee? glissement = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.VerrouillerPourSuiviAsync(projetId, visibles, c) ?? throw new IntrouvableException("Projet introuvable.");
            glissement = await service.RecalculerAsync(projet, utilisateur.Id, horloge.Aujourdhui, c);
            await unite.CommitAsync(c);
        }, ct);
        if (glissement is not null)
        {
            await evenements.PublierAsync(glissement, ct);
        }

        return [.. (await taches.ListerAsync(projetId, ct)).Select(TacheMapper.VersPlanningDto)];
    }
}
