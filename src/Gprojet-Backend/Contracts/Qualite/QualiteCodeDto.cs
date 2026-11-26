namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>
/// Qualité de code SonarQube du projet. <see cref="Disponible"/> faux (intégration non configurée, ou composant inconnu de Sonar) : indicateurs absents.
/// Dette en minutes, couverture en %, porte qualité OK / ERROR.
/// </summary>
public sealed record QualiteCodeDto(bool Disponible, string? CleProjet, decimal? Couverture, int? DetteMinutes, int? Bugs, int? Vulnerabilites, int? CodeSmells, string? PorteQualite);
