using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Front.Api;

/// <summary>Organigramme et agents (API /api/organisation).</summary>
public sealed class OrganisationApiClient(HttpClient http) : ApiClientBase(http)
{
    private const string Entites = "api/organisation/entites";

    public async Task<IReadOnlyList<EntiteOrganisationnelleDto>> ListerEntitesAsync(CancellationToken ct = default) =>
        await GetAsync<List<EntiteOrganisationnelleDto>>(Entites, ct) ?? [];

    public Task<EntiteOrganisationnelleDto?> CreerEntiteAsync(CreerEntiteDto dto, CancellationToken ct = default) =>
        PostAsync<EntiteOrganisationnelleDto>(Entites, dto, ct);

    public Task<EntiteOrganisationnelleDto?> DeplacerEntiteAsync(Guid id, DeplacerEntiteDto dto, CancellationToken ct = default) =>
        PostAsync<EntiteOrganisationnelleDto>($"{Entites}/{id}/deplacer", dto, ct);

    public Task<EntiteOrganisationnelleDto?> NommerResponsableAsync(Guid id, NommerResponsableDto dto, CancellationToken ct = default) =>
        PutAsync<EntiteOrganisationnelleDto>($"{Entites}/{id}/responsable", dto, ct);

    public Task<EntiteOrganisationnelleDto?> DesactiverEntiteAsync(Guid id, VersionEntiteDto dto, CancellationToken ct = default) =>
        PostAsync<EntiteOrganisationnelleDto>($"{Entites}/{id}/desactiver", dto, ct);

    /// <summary>Agents de l'entité et de ses sous-entités, paginés.</summary>
    public async Task<PageDto<AgentDto>> RechercherAgentsAsync(Guid entiteId, int page, int taille, CancellationToken ct = default) =>
        await GetAsync<PageDto<AgentDto>>($"api/organisation/agents?entiteId={entiteId}&page={page}&taille={taille}", ct)
        ?? new PageDto<AgentDto>([], 0, page, taille);
}
