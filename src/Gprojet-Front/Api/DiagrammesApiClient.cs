using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Api;

/// <summary>Diagrammes (MCD, classes, documentaires) d'un modèle (API /api/projets/{projetId}/modeles/{modeleId}/diagrammes).</summary>
public sealed class DiagrammesApiClient(HttpClient http) : ApiClientBase(http)
{
    private static string Racine(Guid projetId, Guid modeleId) => $"api/projets/{projetId}/modeles/{modeleId}/diagrammes";

    public async Task<IReadOnlyList<DiagrammeDto>> ListerAsync(Guid projetId, Guid modeleId, CancellationToken ct = default) =>
        await GetAsync<List<DiagrammeDto>>(Racine(projetId, modeleId), ct) ?? [];

    public Task<DiagrammeDto?> ObtenirAsync(Guid projetId, Guid modeleId, Guid diagrammeId, CancellationToken ct = default) =>
        GetAsync<DiagrammeDto>($"{Racine(projetId, modeleId)}/{diagrammeId}", ct);

    public Task<DiagrammeDto?> CreerAsync(Guid projetId, Guid modeleId, SaisieDiagrammeDto dto, CancellationToken ct = default) =>
        PostAsync<DiagrammeDto>(Racine(projetId, modeleId), dto, ct);

    public Task<DiagrammeDto?> ModifierAsync(Guid projetId, Guid modeleId, Guid diagrammeId, SaisieDiagrammeDto dto, CancellationToken ct = default) =>
        PutAsync<DiagrammeDto>($"{Racine(projetId, modeleId)}/{diagrammeId}", dto, ct);

    public Task SupprimerAsync(Guid projetId, Guid modeleId, Guid diagrammeId, CancellationToken ct = default) =>
        DeleteAsync($"{Racine(projetId, modeleId)}/{diagrammeId}", ct);

    public Task<ElementDiagrammeDto?> AjouterElementAsync(Guid projetId, Guid modeleId, Guid diagrammeId, SaisieElementDiagrammeDto dto, CancellationToken ct = default) =>
        PostAsync<ElementDiagrammeDto>($"{Racine(projetId, modeleId)}/{diagrammeId}/elements", dto, ct);

    public Task<ElementDiagrammeDto?> DeplacerAsync(Guid projetId, Guid modeleId, Guid diagrammeId, Guid elementId, PositionElementDto dto, CancellationToken ct = default) =>
        PutAsync<ElementDiagrammeDto>($"{Racine(projetId, modeleId)}/{diagrammeId}/elements/{elementId}/position", dto, ct);

    public Task RetirerElementAsync(Guid projetId, Guid modeleId, Guid diagrammeId, Guid elementId, CancellationToken ct = default) =>
        DeleteAsync($"{Racine(projetId, modeleId)}/{diagrammeId}/elements/{elementId}", ct);

    public Task<LienDiagrammeDto?> CreerLienAsync(Guid projetId, Guid modeleId, Guid diagrammeId, SaisieLienDiagrammeDto dto, CancellationToken ct = default) =>
        PostAsync<LienDiagrammeDto>($"{Racine(projetId, modeleId)}/{diagrammeId}/liens", dto, ct);

    /// <summary>Export serveur (SVG pour un MCD / classes, PDF pour tous) ; le serveur applique le périmètre du projet.</summary>
    public Task<byte[]> ExporterAsync(Guid projetId, Guid modeleId, Guid diagrammeId, FormatExportDiagrammeDto format, CancellationToken ct = default) =>
        TelechargerAsync($"{Racine(projetId, modeleId)}/{diagrammeId}/export?format={format}", ct);
}
