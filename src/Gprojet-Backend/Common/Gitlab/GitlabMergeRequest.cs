namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Merge request GitLab (sous-ensemble de l'API v4).</summary>
public sealed record GitlabMergeRequest(long Iid, string WebUrl);
