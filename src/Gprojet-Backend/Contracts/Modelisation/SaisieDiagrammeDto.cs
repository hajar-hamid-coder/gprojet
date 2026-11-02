namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>
/// Création ou modification (<see cref="Version"/> exigée) d'un diagramme : générateur (MCD, classes : sans texte) ou documentaire
/// (texte source Mermaid par défaut, liens vers des tickets).
/// </summary>
public sealed record SaisieDiagrammeDto(
    TypeDiagrammeDto Type,
    string Nom,
    uint Version = 0,
    string? SourceTexte = null,
    LangageDiagrammeDto? Langage = null,
    IReadOnlyList<CibleLienDiagrammeDto>? Liens = null);
