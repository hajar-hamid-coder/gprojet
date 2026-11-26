namespace Gprojet.Backend.Common.Qualite;

/// <summary>Mesures SonarQube d'un projet : couverture (%), dette technique (minutes), problèmes ouverts, porte qualité (OK / ERROR).</summary>
public sealed record MesuresSonar(decimal? Couverture, int? DetteMinutes, int? Bugs, int? Vulnerabilites, int? CodeSmells, string? PorteQualite);
