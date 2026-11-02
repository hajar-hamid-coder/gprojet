using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Api;

/// <summary>Métamodèle d'un projet, sous-ensemble utile à l'éditeur de diagrammes (API /api/projets/{projetId}/modeles).</summary>
public sealed class ModelisationApiClient(HttpClient http) : ApiClientBase(http)
{
    private static string Racine(Guid projetId) => $"api/projets/{projetId}/modeles";

    private static string Modele(Guid projetId, Guid modeleId) => $"{Racine(projetId)}/{modeleId}";

    public async Task<IReadOnlyList<ModeleDto>> ListerModelesAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<ModeleDto>>(Racine(projetId), ct) ?? [];

    public Task<ModeleDto?> CreerModeleAsync(Guid projetId, SaisieModeleDto dto, CancellationToken ct = default) =>
        PostAsync<ModeleDto>(Racine(projetId), dto, ct);

    public async Task<IReadOnlyList<ModuleDto>> ListerModulesAsync(Guid projetId, Guid modeleId, CancellationToken ct = default) =>
        await GetAsync<List<ModuleDto>>($"{Modele(projetId, modeleId)}/modules", ct) ?? [];

    public async Task<IReadOnlyList<EntiteDto>> ListerEntitesAsync(Guid projetId, Guid modeleId, CancellationToken ct = default) =>
        await GetAsync<List<EntiteDto>>($"{Modele(projetId, modeleId)}/entites", ct) ?? [];

    public Task<EntiteDto?> CreerEntiteAsync(Guid projetId, Guid modeleId, SaisieEntiteDto dto, CancellationToken ct = default) =>
        PostAsync<EntiteDto>($"{Modele(projetId, modeleId)}/entites", dto, ct);

    public Task<EntiteDto?> ModifierEntiteAsync(Guid projetId, Guid modeleId, Guid entiteId, SaisieEntiteDto dto, CancellationToken ct = default) =>
        PutAsync<EntiteDto>($"{Modele(projetId, modeleId)}/entites/{entiteId}", dto, ct);

    public async Task<IReadOnlyList<AttributDto>> ListerAttributsAsync(Guid projetId, Guid modeleId, Guid entiteId, CancellationToken ct = default) =>
        await GetAsync<List<AttributDto>>($"{Modele(projetId, modeleId)}/entites/{entiteId}/attributs", ct) ?? [];

    public Task<AttributDto?> CreerAttributAsync(Guid projetId, Guid modeleId, Guid entiteId, SaisieAttributDto dto, CancellationToken ct = default) =>
        PostAsync<AttributDto>($"{Modele(projetId, modeleId)}/entites/{entiteId}/attributs", dto, ct);

    public async Task<IReadOnlyList<AssociationDto>> ListerAssociationsAsync(Guid projetId, Guid modeleId, CancellationToken ct = default) =>
        await GetAsync<List<AssociationDto>>($"{Modele(projetId, modeleId)}/associations", ct) ?? [];
}
