namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Vue d'un modèle : les éléments sémantiques qu'elle place et leurs positions.</summary>
public sealed record DiagrammeDto(
    Guid Id,
    Guid ModeleId,
    TypeDiagrammeDto Type,
    string Nom,
    uint Version,
    IReadOnlyList<ElementDiagrammeDto> Elements);
