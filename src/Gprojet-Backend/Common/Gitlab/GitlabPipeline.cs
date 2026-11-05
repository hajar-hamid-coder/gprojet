namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Pipeline GitLab (état : success, failed, running, pending, canceled…).</summary>
public sealed record GitlabPipeline(long Id, string Status, string WebUrl);
