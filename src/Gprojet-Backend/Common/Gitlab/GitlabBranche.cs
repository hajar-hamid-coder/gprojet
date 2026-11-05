namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Branche GitLab (sous-ensemble de l'API v4).</summary>
public sealed record GitlabBranche(string Name, string WebUrl);
