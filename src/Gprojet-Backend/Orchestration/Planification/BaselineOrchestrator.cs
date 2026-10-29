using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Mapping.Planification;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>
/// Cas d'usage des baselines (H-105). Projet hors périmètre de lecture ou baseline d'un autre projet = 404 ; création sous le verrou du
/// projet (photo cohérente), droit d'écriture des tâches contrôlé par <see cref="IBaselineService"/> (403 / 422). Aucune modification
/// ni suppression : une baseline est immuable.
/// </summary>
public sealed class BaselineOrchestrator(
    IBaselineRepository baselines,
    IProjetRepository projets,
    IBaselineService service,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<SaisieBaselineDto> validateur)
{
    public async Task<IReadOnlyList<BaselineDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await VerifierVisibleAsync(projetId, ct);
        return [.. (await baselines.ListerAsync(projetId, ct)).Select(BaselineMapper.VersDto)];
    }

    public async Task<BaselineDetailDto> ObtenirAsync(Guid projetId, Guid baselineId, CancellationToken ct = default)
    {
        var baseline = await ObtenirBaselineAsync(projetId, baselineId, ct);
        var lignes = await baselines.ListerLignesAsync(baselineId, ct);
        return new BaselineDetailDto(BaselineMapper.VersDto(baseline), [.. lignes.Select(BaselineMapper.VersDto)]);
    }

    public async Task<BaselineDto> CreerAsync(Guid projetId, SaisieBaselineDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var visibles = await perimetre.ObtenirAsync(ct);
        Baseline? baseline = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.VerrouillerPourSuiviAsync(projetId, visibles, c) ?? throw new IntrouvableException("Projet introuvable.");
            baseline = await service.CreerAsync(projet, dto.Libelle, utilisateur.Id, horloge.Aujourdhui, c);
            await unite.CommitAsync(c);
        }, ct);
        return BaselineMapper.VersDto(baseline!);
    }

    public async Task<ComparaisonBaselineDto> ComparerAsync(Guid projetId, Guid baselineId, CancellationToken ct = default)
    {
        var baseline = await ObtenirBaselineAsync(projetId, baselineId, ct);
        var comparaison = await service.ComparerAsync(projetId, baseline, ct);
        return new ComparaisonBaselineDto(BaselineMapper.VersDto(baseline),
            [.. comparaison.Phases.Select(BaselineMapper.VersDto)], [.. comparaison.Taches.Select(BaselineMapper.VersDto)]);
    }

    private async Task VerifierVisibleAsync(Guid projetId, CancellationToken ct)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }
    }

    private async Task<Baseline> ObtenirBaselineAsync(Guid projetId, Guid baselineId, CancellationToken ct)
    {
        await VerifierVisibleAsync(projetId, ct);
        return await baselines.ObtenirAsync(projetId, baselineId, ct) ?? throw new IntrouvableException("Baseline introuvable.");
    }
}
