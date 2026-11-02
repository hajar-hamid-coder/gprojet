namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>
/// Vue d'un modèle : les éléments sémantiques qu'elle place et leurs positions ; pour un diagramme documentaire, le texte source
/// (<see cref="SourceTexte"/>, dans le <see cref="Langage"/>) et les <see cref="Liens"/> vers des tickets.
/// </summary>
public sealed record DiagrammeDto(
    Guid Id,
    Guid ModeleId,
    TypeDiagrammeDto Type,
    string Nom,
    uint Version,
    IReadOnlyList<ElementDiagrammeDto> Elements,
    string? SourceTexte = null,
    LangageDiagrammeDto? Langage = null,
    IReadOnlyList<CibleLienDiagrammeDto>? Liens = null);
