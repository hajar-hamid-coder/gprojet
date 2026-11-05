namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Milestone GitLab (sous-ensemble de l'API v4).</summary>
public sealed record GitlabMilestone(long Id, string Title);
