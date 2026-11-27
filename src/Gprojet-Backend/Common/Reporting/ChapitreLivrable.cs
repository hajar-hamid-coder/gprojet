namespace Gprojet.Backend.Common.Reporting;

/// <summary>Chapitre (titre de niveau 1) d'un livrable : paragraphes, puis tableaux (titre de niveau 2 chacun), puis figures.</summary>
public sealed record ChapitreLivrable(string Titre, IReadOnlyList<string> Paragraphes, IReadOnlyList<SectionExport> Tableaux, IReadOnlyList<FigureLivrable> Figures);
