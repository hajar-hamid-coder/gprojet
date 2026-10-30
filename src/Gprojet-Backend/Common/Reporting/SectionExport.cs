namespace Gprojet.Backend.Common.Reporting;

/// <summary>Un tableau d'un rapport exporté : colonnes et lignes déjà mises en forme (texte).</summary>
public sealed record SectionExport(string Titre, IReadOnlyList<string> Colonnes, IReadOnlyList<IReadOnlyList<string>> Lignes);
