namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Place sur le diagramme une entité, une association ou une énumération existante du modèle.</summary>
public sealed record SaisieElementDiagrammeDto(
    TypeElementDiagrammeDto TypeElement,
    Guid ElementId,
    decimal X,
    decimal Y,
    decimal? Largeur = null,
    decimal? Hauteur = null);
