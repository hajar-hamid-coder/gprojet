namespace Gprojet.Backend.Common.Reporting;

/// <summary>Rapport standard prêt à exporter ; <paramref name="Entite"/> alimente l'en-tête et le logo générique (H-007).</summary>
public sealed record RapportExport(string Titre, string Entite, DateOnly Date, IReadOnlyList<SectionExport> Sections);
