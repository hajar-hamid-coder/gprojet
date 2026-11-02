namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Association créée depuis l'éditeur (avec ses pattes) et son placement sur le diagramme.</summary>
public sealed record LienDiagrammeDto(AssociationDto Association, ElementDiagrammeDto Element);
