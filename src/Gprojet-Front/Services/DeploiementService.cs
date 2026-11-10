using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Front.Api;

namespace Gprojet.Front.Services;

/// <summary>Écrans environnements et déploiements : droits, périmètre et règles (PROD réservé aux chefs, approbation par un tiers) sont ceux du serveur ; les erreurs d'API remontent à l'appelant.</summary>
public sealed class DeploiementService(DeploiementsApiClient api, ChargementService chargement)
{
    public async Task<IReadOnlyList<EnvironnementDto>> ListerEnvironnementsAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerEnvironnementsAsync(projetId, ct);
    }

    public async Task<EtatEnvironnementDto> SonderAsync(Guid projetId, Guid environnementId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.SonderAsync(projetId, environnementId, ct) ?? throw new ApiException(404);
    }

    public async Task<PageDto<DeploiementDto>> ListerDeploiementsAsync(Guid projetId, Guid? environnementId, int page, int taille, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerDeploiementsAsync(projetId, environnementId, page, taille, ct);
    }

    public async Task<DeploiementDto> DeclencherAsync(Guid projetId, Guid environnementId, string version, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.DeclencherAsync(projetId, new DeclencherDeploiementDto(version, environnementId), ct) ?? throw new ApiException(404);
    }

    public async Task<DeploiementDto> RollbackAsync(Guid projetId, Guid environnementId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.RollbackAsync(projetId, environnementId, ct) ?? throw new ApiException(404);
    }

    public async Task<DeploiementDto> ApprouverAsync(Guid projetId, Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ApprouverAsync(projetId, id, ct) ?? throw new ApiException(404);
    }

    public async Task<DeploiementDto> RefuserAsync(Guid projetId, Guid id, string? motif, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.RefuserAsync(projetId, id, new RefuserDeploiementDto(string.IsNullOrWhiteSpace(motif) ? null : motif.Trim()), ct) ?? throw new ApiException(404);
    }

    public async Task<IndicateursDoraDto> IndicateursAsync(Guid projetId, Guid? environnementId, int jours, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.IndicateursAsync(projetId, environnementId, jours, ct) ?? throw new ApiException(404);
    }
}
