using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Conception;

namespace Gprojet.Front.Api;

/// <summary>Conception des écrans d'un projet (API /api/projets/{projetId}/conception/ecrans).</summary>
public sealed class ConceptionApiClient(HttpClient http) : ApiClientBase(http)
{
    private static string Racine(Guid projetId) => $"api/projets/{projetId}/conception/ecrans";

    public async Task<PageDto<EcranDto>> ListerAsync(Guid projetId, TypeDeEcran? type, StatutDeEcran? statut, string? recherche, int page, int taille, CancellationToken ct = default)
    {
        var url = $"{Racine(projetId)}?page={page}&taille={taille}";
        url += type is { } t ? $"&type={t}" : "";
        url += statut is { } s ? $"&statut={s}" : "";
        url += string.IsNullOrWhiteSpace(recherche) ? "" : $"&q={Uri.EscapeDataString(recherche.Trim())}";
        return await GetAsync<PageDto<EcranDto>>(url, ct) ?? new PageDto<EcranDto>([], 0, page, taille);
    }

    public async Task<ArborescenceEcransDto> ArborescenceAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<ArborescenceEcransDto>($"{Racine(projetId)}/arborescence", ct) ?? new ArborescenceEcransDto([]);

    public Task<FicheEcranDto?> ObtenirAsync(Guid projetId, Guid ecranId, CancellationToken ct = default) =>
        GetAsync<FicheEcranDto>($"{Racine(projetId)}/{ecranId}", ct);

    public Task<FicheEcranDto?> CreerAsync(Guid projetId, SaisieEcranDto dto, CancellationToken ct = default) =>
        PostAsync<FicheEcranDto>(Racine(projetId), dto, ct);

    public Task<FicheEcranDto?> ModifierAsync(Guid projetId, Guid ecranId, SaisieEcranDto dto, CancellationToken ct = default) =>
        PutAsync<FicheEcranDto>($"{Racine(projetId)}/{ecranId}", dto, ct);

    public Task SupprimerAsync(Guid projetId, Guid ecranId, CancellationToken ct = default) =>
        DeleteAsync($"{Racine(projetId)}/{ecranId}", ct);

    public Task<FicheEcranDto?> AjouterChampAsync(Guid projetId, Guid ecranId, SaisieChampEcranDto dto, CancellationToken ct = default) =>
        PostAsync<FicheEcranDto>($"{Racine(projetId)}/{ecranId}/champs", dto, ct);

    public Task<FicheEcranDto?> ModifierChampAsync(Guid projetId, Guid ecranId, Guid champId, SaisieChampEcranDto dto, CancellationToken ct = default) =>
        PutAsync<FicheEcranDto>($"{Racine(projetId)}/{ecranId}/champs/{champId}", dto, ct);

    public Task SupprimerChampAsync(Guid projetId, Guid ecranId, Guid champId, CancellationToken ct = default) =>
        DeleteAsync($"{Racine(projetId)}/{ecranId}/champs/{champId}", ct);

    public Task<FicheEcranDto?> ReordonnerChampsAsync(Guid projetId, Guid ecranId, IReadOnlyList<Guid> champIds, CancellationToken ct = default) =>
        PutAsync<FicheEcranDto>($"{Racine(projetId)}/{ecranId}/champs/ordre", new ReordonnerChampsDto(champIds), ct);

    public Task<FicheEcranDto?> CreerChampsDepuisEntiteAsync(Guid projetId, Guid ecranId, Guid entiteId, CancellationToken ct = default) =>
        PostAsync<FicheEcranDto>($"{Racine(projetId)}/{ecranId}/champs/depuis-entite/{entiteId}", null, ct);

    public Task<FicheEcranDto?> AjouterActionAsync(Guid projetId, Guid ecranId, SaisieActionEcranDto dto, CancellationToken ct = default) =>
        PostAsync<FicheEcranDto>($"{Racine(projetId)}/{ecranId}/actions", dto, ct);

    public Task<FicheEcranDto?> ModifierActionAsync(Guid projetId, Guid ecranId, Guid actionId, SaisieActionEcranDto dto, CancellationToken ct = default) =>
        PutAsync<FicheEcranDto>($"{Racine(projetId)}/{ecranId}/actions/{actionId}", dto, ct);

    public Task SupprimerActionAsync(Guid projetId, Guid ecranId, Guid actionId, CancellationToken ct = default) =>
        DeleteAsync($"{Racine(projetId)}/{ecranId}/actions/{actionId}", ct);
}
