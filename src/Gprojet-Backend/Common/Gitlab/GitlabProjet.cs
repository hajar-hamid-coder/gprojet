namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Projet GitLab (sous-ensemble de l'API v4).</summary>
public sealed record GitlabProjet(long Id, string PathWithNamespace, string WebUrl);
