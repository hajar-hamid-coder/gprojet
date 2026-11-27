namespace Gprojet.Backend.Services.Planification;

/// <summary>Planning poker tel que le voit un lecteur ; <see cref="Statistiques"/> n'existe qu'après la révélation.</summary>
public sealed record EtatPoker(
    bool Revele,
    decimal? Points,
    IReadOnlyList<(Guid AgentId, decimal? Valeur)> Votes,
    (decimal Min, decimal Max, decimal Moyenne, decimal Mediane)? Statistiques);
