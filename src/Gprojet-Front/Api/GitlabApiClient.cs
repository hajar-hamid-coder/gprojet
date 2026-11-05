using Gprojet.Backend.Contracts.Gitlab;

namespace Gprojet.Front.Api;

/// <summary>Vues GitLab d'un ticket (API /api/projets/{projetId}/tickets/{ticketId}/gitlab).</summary>
public sealed class GitlabApiClient(HttpClient http) : ApiClientBase(http)
{
    private static string Racine(Guid projetId, Guid ticketId) => $"api/projets/{projetId}/tickets/{ticketId}/gitlab";

    public Task<CodeTicketDto?> ObtenirCodeAsync(Guid projetId, Guid ticketId, CancellationToken ct = default) =>
        GetAsync<CodeTicketDto>(Racine(projetId, ticketId), ct);

    public Task<BrancheGitlabDto?> CreerBrancheAsync(Guid projetId, Guid ticketId, CancellationToken ct = default) =>
        PostAsync<BrancheGitlabDto>($"{Racine(projetId, ticketId)}/branche", null, ct);
}
