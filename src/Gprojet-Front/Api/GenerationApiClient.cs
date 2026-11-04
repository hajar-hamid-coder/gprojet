using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Generation;

namespace Gprojet.Front.Api;

/// <summary>Génération de code d'un projet : configuration, templates, prévisualisation / application, archive ZIP, historique (API /api/projets/{projetId}/…/generation).</summary>
public sealed class GenerationApiClient(HttpClient http) : ApiClientBase(http)
{
    private static string Racine(Guid projetId) => $"api/projets/{projetId}/generation";

    private static string Modele(Guid projetId, Guid modeleId) => $"api/projets/{projetId}/modeles/{modeleId}/generation";

    public Task<ConfigGenerationDto?> ObtenirConfigAsync(Guid projetId, CancellationToken ct = default) =>
        GetAsync<ConfigGenerationDto>($"{Racine(projetId)}/configuration", ct);

    public Task<ConfigGenerationDto?> EnregistrerConfigAsync(Guid projetId, SaisieConfigGenerationDto dto, CancellationToken ct = default) =>
        PutAsync<ConfigGenerationDto>($"{Racine(projetId)}/configuration", dto, ct);

    public Task ReinitialiserConfigAsync(Guid projetId, CancellationToken ct = default) => DeleteAsync($"{Racine(projetId)}/configuration", ct);

    public Task<PrevisualisationRegenerationDto?> PrevisualiserAsync(Guid projetId, Guid modeleId, CancellationToken ct = default) =>
        GetAsync<PrevisualisationRegenerationDto>($"{Modele(projetId, modeleId)}/previsualisation", ct);

    public Task<RapportRegenerationDto?> AppliquerAsync(Guid projetId, Guid modeleId, ApplicationRegenerationDto dto, CancellationToken ct = default) =>
        PostAsync<RapportRegenerationDto>($"{Modele(projetId, modeleId)}/application", dto, ct);

    /// <summary>Archive ZIP complète ; un modèle incohérent (422 avec le rapport) rend <see cref="ArchiveGenerationDto.Echec"/> et aucun contenu.</summary>
    public async Task<ArchiveGenerationDto> ZipAsync(Guid projetId, Guid modeleId, string nomFichier, CancellationToken ct = default)
    {
        try
        {
            return new ArchiveGenerationDto(await TelechargerParPostAsync($"{Modele(projetId, modeleId)}/zip", ct), nomFichier, 0, null);
        }
        catch (ApiException e) when (e.Statut == 422 && CorpsDe<ErreursGenerationDto>(e) is { } echec)
        {
            return new ArchiveGenerationDto(null, nomFichier, 0, echec);
        }
    }

    public async Task<PageDto<ExecutionGenerationDto>> ListerExecutionsAsync(Guid projetId, int page, int taille, CancellationToken ct = default) =>
        await GetAsync<PageDto<ExecutionGenerationDto>>($"{Racine(projetId)}/executions?page={page}&taille={taille}", ct)
            ?? new PageDto<ExecutionGenerationDto>([], 0, page, taille);

    public async Task<IReadOnlyList<TemplateGenerationResumeDto>> ListerTemplatesAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<TemplateGenerationResumeDto>>($"{Racine(projetId)}/templates", ct) ?? [];

    public Task<TemplateGenerationDto?> ObtenirTemplateAsync(Guid projetId, string nom, CancellationToken ct = default) =>
        GetAsync<TemplateGenerationDto>($"{Racine(projetId)}/templates/{nom}", ct);

    /// <summary>Enregistre la surcharge ; un template invalide (422) rend les erreurs du rendu d'essai, avec ligne et colonne, et rien n'est enregistré.</summary>
    public async Task<EnregistrementTemplateDto> EnregistrerTemplateAsync(Guid projetId, string nom, SaisieTemplateGenerationDto dto, CancellationToken ct = default)
    {
        try
        {
            return new EnregistrementTemplateDto(await PutAsync<TemplateGenerationDto>($"{Racine(projetId)}/templates/{nom}", dto, ct), null);
        }
        catch (ApiException e) when (e.Statut == 422 && CorpsDe<ErreursGenerationDto>(e) is { } echec)
        {
            return new EnregistrementTemplateDto(null, echec);
        }
    }

    public Task RestaurerTemplateAsync(Guid projetId, string nom, CancellationToken ct = default) => DeleteAsync($"{Racine(projetId)}/templates/{nom}", ct);
}
