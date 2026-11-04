using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Generation;

namespace Gprojet.Front.Services;

/// <summary>
/// Logique d'écran de la génération de code : les règles (cohérence, droits, rendu d'essai des templates, périmètre) sont celles du serveur, ici seuls
/// les appels sont enchaînés. Les erreurs d'API (<see cref="ApiException"/>) remontent à l'appelant ; un 422 de génération rend ses erreurs détaillées.
/// </summary>
public sealed class GenerationService(GenerationApiClient api, ChargementService chargement)
{
    public async Task<ConfigGenerationDto> ObtenirConfigAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirConfigAsync(projetId, ct) ?? throw new ApiException(404);
    }

    public async Task<ConfigGenerationDto> EnregistrerConfigAsync(Guid projetId, FormulaireConfigGeneration f, uint version, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.EnregistrerConfigAsync(projetId, f.VersDto(version), ct) ?? throw new ApiException(404);
    }

    public async Task<ConfigGenerationDto> ReinitialiserConfigAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.ReinitialiserConfigAsync(projetId, ct);
        return await api.ObtenirConfigAsync(projetId, ct) ?? throw new ApiException(404);
    }

    public async Task<PrevisualisationRegenerationDto> PrevisualiserAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.PrevisualiserAsync(projetId, modeleId, ct) ?? throw new ApiException(404);
    }

    public async Task<RapportRegenerationDto> AppliquerAsync(Guid projetId, Guid modeleId, IReadOnlyCollection<string> confirmes, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.AppliquerAsync(projetId, modeleId, new ApplicationRegenerationDto([.. confirmes]), ct) ?? throw new ApiException(404);
    }

    /// <summary>Archive ZIP du modèle, nommée d'après son espace de noms racine et sa version.</summary>
    public async Task<ArchiveGenerationDto> ZipAsync(Guid projetId, ModeleDto modele, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ZipAsync(projetId, modele.Id, $"{modele.NamespaceRacine}-v{modele.NumeroVersion}.zip", ct);
    }

    public async Task<PageDto<ExecutionGenerationDto>> ListerExecutionsAsync(Guid projetId, int page, int taille, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerExecutionsAsync(projetId, page, taille, ct);
    }

    public async Task<IReadOnlyList<TemplateGenerationResumeDto>> ListerTemplatesAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerTemplatesAsync(projetId, ct);
    }

    public async Task<TemplateGenerationDto> ObtenirTemplateAsync(Guid projetId, string nom, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirTemplateAsync(projetId, nom, ct) ?? throw new ApiException(404);
    }

    public async Task<EnregistrementTemplateDto> EnregistrerTemplateAsync(Guid projetId, string nom, FormulaireTemplate f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.EnregistrerTemplateAsync(projetId, nom, f.VersDto(), ct);
    }

    public async Task RestaurerTemplateAsync(Guid projetId, string nom, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.RestaurerTemplateAsync(projetId, nom, ct);
    }
}
