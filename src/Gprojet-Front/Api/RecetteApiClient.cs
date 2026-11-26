using Gprojet.Backend.Contracts.Qualite;

namespace Gprojet.Front.Api;

/// <summary>Cahier de recette d'un projet (API /api/projets/{projetId}/recette).</summary>
public sealed class RecetteApiClient(HttpClient http) : ApiClientBase(http)
{
    private static string Racine(Guid projetId, string suite) => $"api/projets/{projetId}/recette/{suite}";

    public async Task<IReadOnlyList<PlanTestDto>> ListerPlansAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<PlanTestDto>>(Racine(projetId, "plans"), ct) ?? [];

    public Task<PlanTestDto?> CreerPlanAsync(Guid projetId, SaisiePlanTestDto dto, CancellationToken ct = default) =>
        PostAsync<PlanTestDto>(Racine(projetId, "plans"), dto, ct);

    public Task<PlanTestDto?> ChangerStatutPlanAsync(Guid projetId, Guid planId, ChangerStatutPlanTestDto dto, CancellationToken ct = default) =>
        PutAsync<PlanTestDto>(Racine(projetId, $"plans/{planId}/statut"), dto, ct);

    public Task<GenerationCahierDto?> GenererCahierAsync(Guid projetId, Guid planId, CancellationToken ct = default) =>
        PostAsync<GenerationCahierDto>(Racine(projetId, $"plans/{planId}/generer"), null, ct);

    public async Task<IReadOnlyList<CampagneTestDto>> ListerCampagnesAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<CampagneTestDto>>(Racine(projetId, "campagnes"), ct) ?? [];

    public Task<CampagneTestDto?> CreerCampagneAsync(Guid projetId, SaisieCampagneTestDto dto, CancellationToken ct = default) =>
        PostAsync<CampagneTestDto>(Racine(projetId, "campagnes"), dto, ct);

    public Task<DetailCampagneTestDto?> ObtenirCampagneAsync(Guid projetId, Guid campagneId, CancellationToken ct = default) =>
        GetAsync<DetailCampagneTestDto>(Racine(projetId, $"campagnes/{campagneId}"), ct);

    public Task<CampagneTestDto?> TerminerCampagneAsync(Guid projetId, Guid campagneId, CancellationToken ct = default) =>
        PostAsync<CampagneTestDto>(Racine(projetId, $"campagnes/{campagneId}/terminer"), null, ct);

    public Task<ExecutionTestDto?> ExecuterAsync(Guid projetId, Guid campagneId, Guid executionId, ExecuterTestDto dto, CancellationToken ct = default) =>
        PutAsync<ExecutionTestDto>(Racine(projetId, $"campagnes/{campagneId}/executions/{executionId}"), dto, ct);

    public Task<ExecutionTestDto?> RetesterAsync(Guid projetId, Guid campagneId, Guid executionId, CancellationToken ct = default) =>
        PostAsync<ExecutionTestDto>(Racine(projetId, $"campagnes/{campagneId}/executions/{executionId}/retest"), null, ct);

    public Task<AnomalieRecetteDto?> CreerAnomalieAsync(Guid projetId, Guid campagneId, Guid executionId, CreerAnomalieDto dto, CancellationToken ct = default) =>
        PostAsync<AnomalieRecetteDto>(Racine(projetId, $"campagnes/{campagneId}/executions/{executionId}/anomalie"), dto, ct);

    public Task<CouvertureExigencesDto?> CouvertureAsync(Guid projetId, CancellationToken ct = default) =>
        GetAsync<CouvertureExigencesDto>(Racine(projetId, "couverture"), ct);
}
