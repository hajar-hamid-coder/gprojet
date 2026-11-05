namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Merge request listée (état GitLab : opened, merged, closed…).</summary>
public sealed record GitlabMergeRequestResume(long Iid, string Title, string State, string WebUrl);
