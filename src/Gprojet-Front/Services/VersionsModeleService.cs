using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Front.Api;

namespace Gprojet.Front.Services;

/// <summary>
/// Versions d'un modèle, comparaison, circuit de validation et exports serveur. Les règles (cohérence, rôles, transitions) sont celles du serveur :
/// ici seuls les appels sont enchaînés. Les erreurs d'API (<see cref="ApiException"/>) remontent à l'appelant.
/// </summary>
public sealed class VersionsModeleService(ModelisationApiClient modelisation, DiagrammesApiClient diagrammes, ChargementService chargement)
{
    public async Task<ModeleDto> NouvelleVersionAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await modelisation.NouvelleVersionAsync(projetId, modeleId, ct) ?? throw new ApiException(404);
    }

    public async Task<IReadOnlyList<ChangementModeleDto>> ComparerAsync(Guid projetId, Guid de, Guid vers, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await modelisation.ComparerAsync(projetId, de, vers, ct);
    }

    public async Task<EtatValidationModeleDto> EtatAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await modelisation.EtatValidationAsync(projetId, modeleId, ct) ?? throw new ApiException(404);
    }

    public async Task<ModeleDto> TransitionnerAsync(Guid projetId, Guid modeleId, StatutModeleDto cible, string? motif, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await modelisation.TransitionnerAsync(projetId, modeleId, new TransitionModeleDto(cible, motif), ct) ?? throw new ApiException(404);
    }

    public async Task<byte[]> ExporterAsync(Guid projetId, Guid modeleId, Guid diagrammeId, FormatExportDiagrammeDto format, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await diagrammes.ExporterAsync(projetId, modeleId, diagrammeId, format, ct);
    }
}
