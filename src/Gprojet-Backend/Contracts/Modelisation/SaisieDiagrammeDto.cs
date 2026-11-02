namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Création ou modification (<see cref="Version"/> exigée) d'un diagramme générateur (MCD ou classes).</summary>
public sealed record SaisieDiagrammeDto(TypeDiagrammeDto Type, string Nom, uint Version = 0);
