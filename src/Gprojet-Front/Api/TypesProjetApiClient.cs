using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Front.Api;

/// <summary>Types de projet et modèles de phases (API /api/projets/types-projet).</summary>
public sealed class TypesProjetApiClient(HttpClient http) : ApiClientBase(http)
{
    private const string Racine = "api/projets/types-projet";

    public async Task<IReadOnlyList<TypeProjetDto>> ListerAsync(CancellationToken ct = default) =>
        await GetAsync<List<TypeProjetDto>>(Racine, ct) ?? [];

    public Task<TypeProjetDto?> CreerAsync(CreerTypeProjetDto dto, CancellationToken ct = default) =>
        PostAsync<TypeProjetDto>(Racine, dto, ct);

    public Task<TypeProjetDto?> ModifierAsync(Guid id, ModifierTypeProjetDto dto, CancellationToken ct = default) =>
        PutAsync<TypeProjetDto>($"{Racine}/{id}", dto, ct);

    public Task SupprimerAsync(Guid id, CancellationToken ct = default) => DeleteAsync($"{Racine}/{id}", ct);

    public async Task<IReadOnlyList<ModelePhaseDto>> ListerModelesAsync(Guid typeId, CancellationToken ct = default) =>
        await GetAsync<List<ModelePhaseDto>>($"{Racine}/{typeId}/modeles-phases", ct) ?? [];

    public Task<ModelePhaseDto?> AjouterModeleAsync(Guid typeId, DefinirModelePhaseDto dto, CancellationToken ct = default) =>
        PostAsync<ModelePhaseDto>($"{Racine}/{typeId}/modeles-phases", dto, ct);

    public Task<ModelePhaseDto?> ModifierModeleAsync(Guid typeId, Guid modeleId, DefinirModelePhaseDto dto, CancellationToken ct = default) =>
        PutAsync<ModelePhaseDto>($"{Racine}/{typeId}/modeles-phases/{modeleId}", dto, ct);

    public Task SupprimerModeleAsync(Guid typeId, Guid modeleId, CancellationToken ct = default) =>
        DeleteAsync($"{Racine}/{typeId}/modeles-phases/{modeleId}", ct);

    public async Task<IReadOnlyList<ModelePhaseDto>> ReordonnerAsync(Guid typeId, ReordonnerModelesPhasesDto dto, CancellationToken ct = default) =>
        await PutAsync<List<ModelePhaseDto>>($"{Racine}/{typeId}/modeles-phases/ordre", dto, ct) ?? [];
}
