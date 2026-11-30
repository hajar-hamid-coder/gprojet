using Gprojet.Backend.Contracts.Commun;

namespace Gprojet.Front.Api;

/// <summary>Vues enregistrées et filtres avancés (API /api/vues).</summary>
public sealed class VuesApiClient(HttpClient http) : ApiClientBase(http)
{
    private const string Racine = "api/vues";

    public async Task<IReadOnlyList<VueDto>> ListerAsync(CancellationToken ct = default) =>
        await GetAsync<List<VueDto>>(Racine, ct) ?? [];

    public Task<VueDto?> CreerAsync(SaisieVueDto dto, CancellationToken ct = default) => PostAsync<VueDto>(Racine, dto, ct);

    public Task<VueDto?> ModifierAsync(Guid id, SaisieVueDto dto, CancellationToken ct = default) => PutAsync<VueDto>($"{Racine}/{id}", dto, ct);

    public Task SupprimerAsync(Guid id, CancellationToken ct = default) => DeleteAsync($"{Racine}/{id}", ct);

    public async Task<IReadOnlyList<LigneVueDto>> ResultatsAsync(Guid id, CancellationToken ct = default) =>
        await GetAsync<List<LigneVueDto>>($"{Racine}/{id}/resultats", ct) ?? [];

    public async Task<IReadOnlyList<ChampVueDto>> ChampsAsync(CibleDeVue cible, CancellationToken ct = default) =>
        await GetAsync<List<ChampVueDto>>($"{Racine}/champs?cible={cible}", ct) ?? [];

    public async Task<AnalyseRequeteDto> AnalyserAsync(SaisieRequeteDto dto, CancellationToken ct = default) =>
        await PostAsync<AnalyseRequeteDto>($"{Racine}/analyse", dto, ct) ?? new AnalyseRequeteDto(false, null, null);

    public async Task<IReadOnlyList<LigneVueDto>> ExecuterAsync(SaisieRequeteDto dto, CancellationToken ct = default) =>
        await PostAsync<List<LigneVueDto>>($"{Racine}/executer", dto, ct) ?? [];
}
