namespace Gprojet.Backend.Services.Gitlab;

public sealed record BrancheTicket(string Nom, string Url, string? PipelineStatut, string? PipelineUrl);
