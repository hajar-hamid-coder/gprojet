using System.Globalization;
using Gprojet.Backend.Contracts.Temps;

namespace Gprojet.Front.Api;

/// <summary>Feuilles de temps, saisies, chronomètre et validation (API /api/temps/...).</summary>
public sealed class TempsApiClient(HttpClient http) : ApiClientBase(http)
{
    private static string Jour(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public async Task<IReadOnlyList<CategorieActiviteDto>> ListerCategoriesAsync(CancellationToken ct = default) =>
        await GetAsync<List<CategorieActiviteDto>>("api/temps/categories-activite", ct) ?? [];

    /// <summary>Feuille de la semaine commençant ce lundi (brouillon virtuel, Id nul, si elle n'existe pas encore).</summary>
    public Task<FeuilleTempsDto?> ObtenirFeuilleAsync(DateOnly lundi, CancellationToken ct = default) =>
        GetAsync<FeuilleTempsDto>($"api/temps/feuilles/{Jour(lundi)}", ct);

    public Task<FeuilleTempsDto?> SoumettreAsync(DateOnly lundi, CancellationToken ct = default) =>
        PostAsync<FeuilleTempsDto>($"api/temps/feuilles/{Jour(lundi)}/soumission", null, ct);

    public Task<SaisieTempsDto?> CreerSaisieAsync(SaisirTempsDto dto, CancellationToken ct = default) =>
        PostAsync<SaisieTempsDto>("api/temps/saisies", dto, ct);

    public Task<SaisieTempsDto?> ModifierSaisieAsync(Guid id, SaisirTempsDto dto, CancellationToken ct = default) =>
        PutAsync<SaisieTempsDto>($"api/temps/saisies/{id}", dto, ct);

    public Task SupprimerSaisieAsync(Guid id, CancellationToken ct = default) => DeleteAsync($"api/temps/saisies/{id}", ct);

    /// <summary>Null (204) s'il n'y a aucun chronomètre actif.</summary>
    public Task<ChronometreDto?> ObtenirChronometreAsync(CancellationToken ct = default) => GetAsync<ChronometreDto>("api/temps/chronometre", ct);

    public Task<ChronometreDto?> DemarrerChronometreAsync(DemarrerChronometreDto dto, CancellationToken ct = default) =>
        PostAsync<ChronometreDto>("api/temps/chronometre", dto, ct);

    public Task<SaisieTempsDto?> ArreterChronometreAsync(CancellationToken ct = default) =>
        PostAsync<SaisieTempsDto>("api/temps/chronometre/arreter", null, ct);

    public async Task<IReadOnlyList<FeuilleAValiderDto>> ListerValidationsAsync(CancellationToken ct = default) =>
        await GetAsync<List<FeuilleAValiderDto>>("api/temps/validations", ct) ?? [];

    public Task<FeuilleTempsDto?> ObtenirValidationAsync(Guid id, CancellationToken ct = default) =>
        GetAsync<FeuilleTempsDto>($"api/temps/validations/{id}", ct);

    public Task DeciderAsync(Guid id, DeciderFeuilleTempsDto dto, CancellationToken ct = default) =>
        PostAsync<object>($"api/temps/validations/{id}/decision", dto, ct);

    public Task<ResultatVerrouillageDto?> VerrouillerAsync(VerrouillerPeriodeDto dto, CancellationToken ct = default) =>
        PostAsync<ResultatVerrouillageDto>("api/temps/verrouillages", dto, ct);

    public async Task<IReadOnlyList<LigneConsolidationTempsDto>> ConsoliderAsync(DateOnly debut, DateOnly fin, CancellationToken ct = default) =>
        await GetAsync<List<LigneConsolidationTempsDto>>($"api/temps/consolidation?debut={Jour(debut)}&fin={Jour(fin)}", ct) ?? [];

    public async Task<IReadOnlyList<LignePlanChargeDto>> ObtenirPlanChargeAsync(DateOnly debut, DateOnly fin, NiveauDePlanCharge niveau, Guid? entiteId, CancellationToken ct = default) =>
        await GetAsync<List<LignePlanChargeDto>>($"api/temps/plan-de-charge?debut={Jour(debut)}&fin={Jour(fin)}&niveau={niveau.ToString().ToLowerInvariant()}{(entiteId is { } e ? $"&entiteId={e}" : "")}", ct) ?? [];
}
