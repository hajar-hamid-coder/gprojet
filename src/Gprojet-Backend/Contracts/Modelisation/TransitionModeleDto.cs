namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Demande de changement de statut d'un modèle ; <see cref="Motif"/> obligatoire pour revenir en brouillon.</summary>
public sealed record TransitionModeleDto(StatutModeleDto Cible, string? Motif = null);
