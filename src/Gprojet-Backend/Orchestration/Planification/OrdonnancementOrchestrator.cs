using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Planification;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Commun.Evenements;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Planification.Evenements;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>
/// Cas d'usage des dépendances et du démarrage des tâches (H-097). Projet hors périmètre de lecture, tâche ou dépendance absente
/// (y compris une tâche d'un autre projet) = 404 ; règles : <see cref="IOrdonnancementService"/>.
/// </summary>
public sealed class OrdonnancementOrchestrator(
    IDependanceTacheRepository dependances,
    ITacheRepository taches,
    IProjetRepository projets,
    IOrdonnancementService service,
    IPlanningService planning,
    IAvancementService avancement,
    IPublicateurEvenements evenements,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<SaisieDependanceDto> validateur,
    IValidator<DemarrerTacheDto> validateurDemarrage)
{
    public async Task<IReadOnlyList<DependanceDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await ExigerVisibleAsync(projetId, ct);
        return [.. (await dependances.ListerAsync(projetId, ct)).Select(DependanceMapper.VersDto)];
    }

    public async Task<DependanceDto> CreerAsync(Guid projetId, SaisieDependanceDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var dependance = Saisir(dto);
        await EcrireAsync(projetId, async (projet, c) =>
        {
            await ExigerTachesAsync(projetId, dto, c);
            await service.AjouterDependanceAsync(projet, dependance, utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return DependanceMapper.VersDto(dependance);
    }

    public async Task<DependanceDto> ModifierAsync(Guid projetId, Guid dependanceId, SaisieDependanceDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        DependanceTache? existante = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            existante = await ObtenirAsync(projetId, dependanceId, c);
            dependances.AppliquerVersionAttendue(existante, dto.Version);
            await ExigerTachesAsync(projetId, dto, c);
            await service.ModifierDependanceAsync(projet, existante, Saisir(dto), utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return DependanceMapper.VersDto(existante!);
    }

    public Task SupprimerAsync(Guid projetId, Guid dependanceId, CancellationToken ct = default) =>
        EcrireAsync(projetId, async (projet, c) =>
            await service.SupprimerDependanceAsync(projet, await ObtenirAsync(projetId, dependanceId, c), utilisateur.Id, horloge.Aujourdhui, c), ct);

    public async Task<TacheDto> DemarrerAsync(Guid projetId, Guid tacheId, DemarrerTacheDto dto, CancellationToken ct = default)
    {
        await validateurDemarrage.ValidateAndThrowAsync(dto, ct);
        Tache? tache = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            tache = await ObtenirTacheAsync(projetId, tacheId, c);
            taches.AppliquerVersionAttendue(tache, dto.Version);
            await service.DemarrerAsync(projet, tache, dto.Justification, utilisateur.Id, horloge.Maintenant, c);
        }, ct);
        await evenements.PublierAsync(new StatutElementModifie(TypeCibleCommentaire.Tache, tacheId, projetId, utilisateur.Id), ct);
        return TacheMapper.VersDto(tache!);
    }

    public async Task<TacheDto> TerminerAsync(Guid projetId, Guid tacheId, CloreTacheDto dto, CancellationToken ct = default)
    {
        Tache? tache = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            tache = await ObtenirTacheAsync(projetId, tacheId, c);
            taches.AppliquerVersionAttendue(tache, dto.Version);
            await service.TerminerAsync(projet, tache, utilisateur.Id, horloge.Maintenant, c);
        }, ct);
        await evenements.PublierAsync(new StatutElementModifie(TypeCibleCommentaire.Tache, tacheId, projetId, utilisateur.Id), ct);
        return TacheMapper.VersDto(tache!);
    }

    public async Task<IReadOnlyList<DerogationDto>> ListerDerogationsAsync(Guid projetId, Guid tacheId, CancellationToken ct = default)
    {
        await ExigerVisibleAsync(projetId, ct);
        await ObtenirTacheAsync(projetId, tacheId, ct);
        return [.. (await dependances.ListerDerogationsAsync(tacheId, ct)).Select(DependanceMapper.VersDto)];
    }

    private async Task ExigerVisibleAsync(Guid projetId, CancellationToken ct)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }
    }

    private async Task EcrireAsync(Guid projetId, Func<Projet, CancellationToken, Task> operation, CancellationToken ct)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        FinProjetGlissee? glissement = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.VerrouillerPourSuiviAsync(projetId, visibles, c) ?? throw new IntrouvableException("Projet introuvable.");
            await operation(projet, c);
            await unite.CommitAsync(c);
            await avancement.RecalculerAsync(projet, c); // la charge saisie sur la tâche (entrée du CPM) n'est pas modifiée
            glissement = await planning.AppliquerAsync(projet, utilisateur.Id, c); // recalcul en cascade, sous le même verrou
            await unite.CommitAsync(c);
        }, ct);
        if (glissement is not null)
        {
            await evenements.PublierAsync(glissement, ct);
        }
    }

    /// <summary>Les deux tâches doivent appartenir au projet : une tâche d'un autre projet est introuvable (404).</summary>
    private async Task ExigerTachesAsync(Guid projetId, SaisieDependanceDto dto, CancellationToken ct)
    {
        await ObtenirTacheAsync(projetId, dto.PredecesseurId, ct);
        await ObtenirTacheAsync(projetId, dto.SuccesseurId, ct);
    }

    private async Task<Tache> ObtenirTacheAsync(Guid projetId, Guid tacheId, CancellationToken ct) =>
        await taches.ObtenirAsync(projetId, tacheId, ct) ?? throw new IntrouvableException("Tâche introuvable.");

    private async Task<DependanceTache> ObtenirAsync(Guid projetId, Guid dependanceId, CancellationToken ct) =>
        await dependances.ObtenirAsync(projetId, dependanceId, ct) ?? throw new IntrouvableException("Dépendance introuvable.");

    private static DependanceTache Saisir(SaisieDependanceDto dto) => new()
    {
        PredecesseurId = dto.PredecesseurId,
        SuccesseurId = dto.SuccesseurId,
        TypeLien = DependanceMapper.VersEntite(dto.TypeLien),
        DelaiJ = dto.DelaiJ,
    };
}
