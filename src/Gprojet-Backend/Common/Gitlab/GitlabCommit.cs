namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Commit GitLab (sous-ensemble de l'API v4).</summary>
public sealed record GitlabCommit(string Id, string Title, string AuthorName, string WebUrl);
