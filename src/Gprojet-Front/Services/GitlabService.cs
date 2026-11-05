using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Front.Api;

namespace Gprojet.Front.Services;

/// <summary>Onglet « Code » d'un ticket : le périmètre, les droits et le dépôt cible sont ceux du serveur ; les erreurs d'API remontent à l'appelant.</summary>
public sealed class GitlabService(GitlabApiClient api, ChargementService chargement)
{
    public async Task<CodeTicketDto> ObtenirCodeAsync(Guid projetId, Guid ticketId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirCodeAsync(projetId, ticketId, ct) ?? throw new ApiException(404);
    }

    public async Task<BrancheGitlabDto> CreerBrancheAsync(Guid projetId, Guid ticketId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerBrancheAsync(projetId, ticketId, ct) ?? throw new ApiException(404);
    }
}
