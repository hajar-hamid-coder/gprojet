namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Groupe GitLab (sous-ensemble de l'API v4).</summary>
public sealed record GitlabGroupe(long Id, string FullPath, string WebUrl);
