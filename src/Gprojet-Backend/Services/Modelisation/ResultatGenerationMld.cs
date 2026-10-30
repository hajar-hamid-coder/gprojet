namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Issue d'une génération du MLD : refusée (défauts de cohérence de gravité ERREUR, rien n'est écrit) ou faite (conflits de surcharge éventuels).</summary>
public sealed record ResultatGenerationMld(IReadOnlyList<DefautCoherence> DefautsBloquants, IReadOnlyList<ConflitSurcharge> Conflits);
