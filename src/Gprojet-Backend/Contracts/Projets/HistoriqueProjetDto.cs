namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Ligne du journal d'audit d'un projet. <see cref="Action"/> : Creation, Modification, Suppression ou Restauration.</summary>
public sealed record HistoriqueProjetDto(
    long Id,
    Guid ProjetId,
    DateTimeOffset DateAction,
    string Action,
    string? Champ,
    string? AncienneValeur,
    string? NouvelleValeur,
    string? AgentLibelle = null);
