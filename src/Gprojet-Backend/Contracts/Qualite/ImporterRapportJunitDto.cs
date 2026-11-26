namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Rapport JUnit XML d'un pipeline GitLab (contenu du fichier) et, si connu, l'identifiant du pipeline d'origine.</summary>
public sealed record ImporterRapportJunitDto(string Rapport, string? PipelineId = null);
