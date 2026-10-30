namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Issue d'une génération du script SQL : refusée (défauts de cohérence de gravité ERREUR, <see cref="Sql"/> null) ou faite.</summary>
public sealed record ResultatGenerationMpd(IReadOnlyList<DefautCoherence> DefautsBloquants, string? Sql);
