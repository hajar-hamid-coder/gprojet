namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Client de l'API GitLab v4 (implémentation dans l'Infrastructure). Toute erreur remonte en <see cref="GitlabException"/>.</summary>
public interface IClientGitlab
{
    Task<IReadOnlyList<GitlabProjet>> ListerProjetsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<GitlabIssue>> ListerIssuesAsync(long projetId, CancellationToken ct = default);
}
