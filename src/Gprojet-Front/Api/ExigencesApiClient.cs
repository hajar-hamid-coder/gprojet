using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Front.Api;

/// <summary>Exigences d'un projet (API /api/projets/{projetId}/exigences, /user-stories, /regles-gestion, /glossaire, /demandes-changement).</summary>
public sealed class ExigencesApiClient(HttpClient http) : ApiClientBase(http)
{
    private static string Racine(Guid projetId, string ressource) => $"api/projets/{projetId}/{ressource}";

    public async Task<PageDto<ExigenceDto>> ListerExigencesAsync(Guid projetId, TypeDeExigence? type, StatutDeExigence? statut, PrioriteDeExigence? priorite, string? recherche, int page, int taille, CancellationToken ct = default)
    {
        var url = $"{Racine(projetId, "exigences")}?page={page}&taille={taille}";
        url += type is { } t ? $"&type={t}" : "";
        url += statut is { } s ? $"&statut={s}" : "";
        url += priorite is { } p ? $"&priorite={p}" : "";
        url += string.IsNullOrWhiteSpace(recherche) ? "" : $"&q={Uri.EscapeDataString(recherche.Trim())}";
        return await GetAsync<PageDto<ExigenceDto>>(url, ct) ?? new PageDto<ExigenceDto>([], 0, page, taille);
    }

    public Task<ExigenceDto?> ObtenirExigenceAsync(Guid projetId, Guid id, CancellationToken ct = default) =>
        GetAsync<ExigenceDto>($"{Racine(projetId, "exigences")}/{id}", ct);

    public async Task<IReadOnlyList<ExigenceDto>> ListerVersionsAsync(Guid projetId, Guid id, CancellationToken ct = default) =>
        await GetAsync<List<ExigenceDto>>($"{Racine(projetId, "exigences")}/{id}/versions", ct) ?? [];

    public Task<ExigenceDto?> CreerExigenceAsync(Guid projetId, SaisieExigenceDto dto, CancellationToken ct = default) =>
        PostAsync<ExigenceDto>(Racine(projetId, "exigences"), dto, ct);

    public Task<ExigenceDto?> ModifierExigenceAsync(Guid projetId, Guid id, SaisieExigenceDto dto, CancellationToken ct = default) =>
        PutAsync<ExigenceDto>($"{Racine(projetId, "exigences")}/{id}", dto, ct);

    public Task<ExigenceDto?> ChangerStatutAsync(Guid projetId, Guid id, ChangerStatutExigenceDto dto, CancellationToken ct = default) =>
        PutAsync<ExigenceDto>($"{Racine(projetId, "exigences")}/{id}/statut", dto, ct);

    public Task SupprimerExigenceAsync(Guid projetId, Guid id, CancellationToken ct = default) =>
        DeleteAsync($"{Racine(projetId, "exigences")}/{id}", ct);

    public async Task<IReadOnlyList<UserStoryDto>> ListerUserStoriesAsync(Guid projetId, Guid? exigenceId, CancellationToken ct = default) =>
        await GetAsync<List<UserStoryDto>>($"{Racine(projetId, "user-stories")}{(exigenceId is { } e ? $"?exigenceId={e}" : "")}", ct) ?? [];

    public Task<UserStoryDto?> CreerUserStoryAsync(Guid projetId, SaisieUserStoryDto dto, CancellationToken ct = default) =>
        PostAsync<UserStoryDto>(Racine(projetId, "user-stories"), dto, ct);

    public Task<UserStoryDto?> ModifierUserStoryAsync(Guid projetId, Guid id, SaisieUserStoryDto dto, CancellationToken ct = default) =>
        PutAsync<UserStoryDto>($"{Racine(projetId, "user-stories")}/{id}", dto, ct);

    public Task SupprimerUserStoryAsync(Guid projetId, Guid id, CancellationToken ct = default) =>
        DeleteAsync($"{Racine(projetId, "user-stories")}/{id}", ct);

    public Task<UserStoryDto?> AjouterCritereAsync(Guid projetId, Guid storyId, SaisieCritereAcceptationDto dto, CancellationToken ct = default) =>
        PostAsync<UserStoryDto>($"{Racine(projetId, "user-stories")}/{storyId}/criteres", dto, ct);

    public Task<UserStoryDto?> ModifierCritereAsync(Guid projetId, Guid storyId, Guid critereId, SaisieCritereAcceptationDto dto, CancellationToken ct = default) =>
        PutAsync<UserStoryDto>($"{Racine(projetId, "user-stories")}/{storyId}/criteres/{critereId}", dto, ct);

    public Task SupprimerCritereAsync(Guid projetId, Guid storyId, Guid critereId, CancellationToken ct = default) =>
        DeleteAsync($"{Racine(projetId, "user-stories")}/{storyId}/criteres/{critereId}", ct);

    public async Task<IReadOnlyList<RegleGestionDto>> ListerReglesAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<RegleGestionDto>>(Racine(projetId, "regles-gestion"), ct) ?? [];

    public Task<RegleGestionDto?> CreerRegleAsync(Guid projetId, SaisieRegleGestionDto dto, CancellationToken ct = default) =>
        PostAsync<RegleGestionDto>(Racine(projetId, "regles-gestion"), dto, ct);

    public Task<RegleGestionDto?> ModifierRegleAsync(Guid projetId, Guid id, SaisieRegleGestionDto dto, CancellationToken ct = default) =>
        PutAsync<RegleGestionDto>($"{Racine(projetId, "regles-gestion")}/{id}", dto, ct);

    public Task SupprimerRegleAsync(Guid projetId, Guid id, CancellationToken ct = default) =>
        DeleteAsync($"{Racine(projetId, "regles-gestion")}/{id}", ct);

    public async Task<IReadOnlyList<TermeGlossaireDto>> ListerTermesAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<TermeGlossaireDto>>(Racine(projetId, "glossaire"), ct) ?? [];

    public Task<TermeGlossaireDto?> CreerTermeAsync(Guid projetId, SaisieTermeGlossaireDto dto, CancellationToken ct = default) =>
        PostAsync<TermeGlossaireDto>(Racine(projetId, "glossaire"), dto, ct);

    public Task<TermeGlossaireDto?> ModifierTermeAsync(Guid projetId, Guid id, SaisieTermeGlossaireDto dto, CancellationToken ct = default) =>
        PutAsync<TermeGlossaireDto>($"{Racine(projetId, "glossaire")}/{id}", dto, ct);

    public Task SupprimerTermeAsync(Guid projetId, Guid id, CancellationToken ct = default) =>
        DeleteAsync($"{Racine(projetId, "glossaire")}/{id}", ct);

    public async Task<PageDto<DemandeChangementDto>> ListerDemandesAsync(Guid projetId, StatutDeDemandeChangement? statut, int page, int taille, CancellationToken ct = default) =>
        await GetAsync<PageDto<DemandeChangementDto>>($"{Racine(projetId, "demandes-changement")}?page={page}&taille={taille}{(statut is { } s ? $"&statut={s}" : "")}", ct)
            ?? new PageDto<DemandeChangementDto>([], 0, page, taille);

    public Task<DemandeChangementDto?> CreerDemandeAsync(Guid projetId, SaisieDemandeChangementDto dto, CancellationToken ct = default) =>
        PostAsync<DemandeChangementDto>(Racine(projetId, "demandes-changement"), dto, ct);

    public Task<DemandeChangementDto?> AnalyserDemandeAsync(Guid projetId, Guid id, AnalyseDemandeChangementDto dto, CancellationToken ct = default) =>
        PutAsync<DemandeChangementDto>($"{Racine(projetId, "demandes-changement")}/{id}/analyse", dto, ct);

    public Task<DemandeChangementDto?> AccepterDemandeAsync(Guid projetId, Guid id, DecisionDemandeChangementDto dto, CancellationToken ct = default) =>
        PostAsync<DemandeChangementDto>($"{Racine(projetId, "demandes-changement")}/{id}/acceptation", dto, ct);

    public Task<DemandeChangementDto?> RejeterDemandeAsync(Guid projetId, Guid id, DecisionDemandeChangementDto dto, CancellationToken ct = default) =>
        PostAsync<DemandeChangementDto>($"{Racine(projetId, "demandes-changement")}/{id}/rejet", dto, ct);

    public Task<MatriceTracabiliteDto?> MatriceTracabiliteAsync(Guid projetId, CancellationToken ct = default) =>
        GetAsync<MatriceTracabiliteDto>($"{Racine(projetId, "exigences")}/tracabilite", ct);

    public Task<TrousTracabiliteDto?> TrousTracabiliteAsync(Guid projetId, CancellationToken ct = default) =>
        GetAsync<TrousTracabiliteDto>($"{Racine(projetId, "exigences")}/tracabilite/trous", ct);

    public Task<byte[]> ExporterTracabiliteAsync(Guid projetId, CancellationToken ct = default) =>
        TelechargerAsync($"{Racine(projetId, "exigences")}/tracabilite/export?format=csv", ct);
}
