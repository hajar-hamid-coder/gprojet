namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Rapport GitLab (contenu JSON du fichier gl-*-report.json) à importer en tickets VULNERABILITE dans la tâche <paramref name="TacheId"/>.</summary>
public sealed record ImporterRapportSecuriteDto(Guid TacheId, SourceDeVulnerabilite Source, string Rapport);
