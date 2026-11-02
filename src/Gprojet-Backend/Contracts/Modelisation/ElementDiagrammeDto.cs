namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Placement d'une entité, association ou énumération du modèle (<see cref="ElementId"/>) sur un diagramme.</summary>
public sealed record ElementDiagrammeDto(
    Guid Id,
    Guid DiagrammeId,
    TypeElementDiagrammeDto TypeElement,
    Guid ElementId,
    decimal X,
    decimal Y,
    decimal? Largeur,
    decimal? Hauteur,
    uint Version);
