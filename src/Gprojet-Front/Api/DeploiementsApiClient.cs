using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Deploiement;

namespace Gprojet.Front.Api;

/// <summary>Environnements et déploiements d'un projet (API /api/projets/{projetId}/environnements et /deploiements), indicateurs DORA compris.</summary>
public sealed class DeploiementsApiClient(HttpClient http) : ApiClientBase(http)
{
    private static string Env(Guid projetId) => $"api/projets/{projetId}/environnements";

    private static string Dep(Guid projetId) => $"api/projets/{projetId}/deploiements";

    public async Task<IReadOnlyList<EnvironnementDto>> ListerEnvironnementsAsync(Guid projetId, CancellationToken ct = default) =>
        await GetAsync<List<EnvironnementDto>>(Env(projetId), ct) ?? [];

    public Task<EtatEnvironnementDto?> SonderAsync(Guid projetId, Guid environnementId, CancellationToken ct = default) =>
        PostAsync<EtatEnvironnementDto>($"{Env(projetId)}/{environnementId}/etat/sonder", null, ct);

    public Task<DeploiementDto?> RollbackAsync(Guid projetId, Guid environnementId, CancellationToken ct = default) =>
        PostAsync<DeploiementDto>($"{Env(projetId)}/{environnementId}/rollback", null, ct);

    public async Task<PageDto<DeploiementDto>> ListerDeploiementsAsync(Guid projetId, Guid? environnementId, int page, int taille, CancellationToken ct = default) =>
        await GetAsync<PageDto<DeploiementDto>>($"{Dep(projetId)}?page={page}&taille={taille}{(environnementId is { } e ? $"&environnementId={e}" : "")}", ct)
            ?? new PageDto<DeploiementDto>([], 0, page, taille);

    public Task<DeploiementDto?> DeclencherAsync(Guid projetId, DeclencherDeploiementDto dto, CancellationToken ct = default) =>
        PostAsync<DeploiementDto>(Dep(projetId), dto, ct);

    public Task<DeploiementDto?> ApprouverAsync(Guid projetId, Guid id, CancellationToken ct = default) =>
        PostAsync<DeploiementDto>($"{Dep(projetId)}/{id}/approuver", null, ct);

    public Task<DeploiementDto?> RefuserAsync(Guid projetId, Guid id, RefuserDeploiementDto dto, CancellationToken ct = default) =>
        PostAsync<DeploiementDto>($"{Dep(projetId)}/{id}/refuser", dto, ct);

    public Task<IndicateursDoraDto?> IndicateursAsync(Guid projetId, Guid? environnementId, int jours, CancellationToken ct = default) =>
        GetAsync<IndicateursDoraDto>($"{Dep(projetId)}/indicateurs?jours={jours}{(environnementId is { } e ? $"&environnementId={e}" : "")}", ct);
}
