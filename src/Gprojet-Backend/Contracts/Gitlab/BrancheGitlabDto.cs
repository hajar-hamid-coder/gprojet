namespace Gprojet.Backend.Contracts.Gitlab;

/// <summary>Branche d'un ticket avec l'état (GitLab : success, failed, running, pending, canceled…) de son dernier pipeline.</summary>
public sealed record BrancheGitlabDto(string Nom, string Url, string? PipelineStatut, string? PipelineUrl);
