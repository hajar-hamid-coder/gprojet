namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Motif de la décision : obligatoire pour un rejet, facultatif pour une acceptation.</summary>
public sealed record DecisionDemandeChangementDto(string? Motif = null);
