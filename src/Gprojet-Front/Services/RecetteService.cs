using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Qualite;
using Gprojet.Front.Api;

namespace Gprojet.Front.Services;

/// <summary>Écrans du cahier de recette : droits, statuts et règles sont ceux du serveur ; les erreurs d'API remontent à l'appelant.</summary>
public sealed class RecetteService(RecetteApiClient api, PlanificationApiClient planification, ChargementService chargement)
{
    /// <summary>Plans, campagnes et couverture, chargés ensemble.</summary>
    public async Task<(IReadOnlyList<PlanTestDto> Plans, IReadOnlyList<CampagneTestDto> Campagnes, CouvertureExigencesDto Couverture)> ChargerAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var plans = api.ListerPlansAsync(projetId, ct);
        var campagnes = api.ListerCampagnesAsync(projetId, ct);
        var couverture = api.CouvertureAsync(projetId, ct);
        await Task.WhenAll(plans, campagnes, couverture);
        return (await plans, await campagnes, await couverture ?? throw new ApiException(404));
    }

    public async Task<PlanTestDto> CreerPlanAsync(Guid projetId, SaisiePlanTestDto dto, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerPlanAsync(projetId, dto, ct) ?? throw new ApiException(404);
    }

    public async Task<PlanTestDto> ChangerStatutPlanAsync(Guid projetId, Guid planId, StatutDePlanTest statut, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ChangerStatutPlanAsync(projetId, planId, new ChangerStatutPlanTestDto(statut), ct) ?? throw new ApiException(404);
    }

    public async Task<GenerationCahierDto> GenererCahierAsync(Guid projetId, Guid planId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.GenererCahierAsync(projetId, planId, ct) ?? throw new ApiException(404);
    }

    public async Task<CampagneTestDto> CreerCampagneAsync(Guid projetId, SaisieCampagneTestDto dto, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerCampagneAsync(projetId, dto, ct) ?? throw new ApiException(404);
    }

    /// <summary>Campagne avec ses cas, ses exécutions et les tâches du projet (accueil des anomalies).</summary>
    public async Task<(DetailCampagneTestDto Detail, IReadOnlyList<TacheDto> Taches)> ChargerCampagneAsync(Guid projetId, Guid campagneId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var detail = api.ObtenirCampagneAsync(projetId, campagneId, ct);
        var taches = planification.ListerTachesAsync(projetId, ct);
        await Task.WhenAll(detail, taches);
        return (await detail ?? throw new ApiException(404), await taches);
    }

    public async Task<CampagneTestDto> TerminerCampagneAsync(Guid projetId, Guid campagneId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.TerminerCampagneAsync(projetId, campagneId, ct) ?? throw new ApiException(404);
    }

    public async Task<ExecutionTestDto> ExecuterAsync(Guid projetId, Guid campagneId, Guid executionId, ExecuterTestDto dto, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ExecuterAsync(projetId, campagneId, executionId, dto, ct) ?? throw new ApiException(404);
    }

    public async Task<ExecutionTestDto> RetesterAsync(Guid projetId, Guid campagneId, Guid executionId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.RetesterAsync(projetId, campagneId, executionId, ct) ?? throw new ApiException(404);
    }

    public async Task<AnomalieRecetteDto> CreerAnomalieAsync(Guid projetId, Guid campagneId, Guid executionId, Guid tacheId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerAnomalieAsync(projetId, campagneId, executionId, new CreerAnomalieDto(tacheId), ct) ?? throw new ApiException(404);
    }
}
