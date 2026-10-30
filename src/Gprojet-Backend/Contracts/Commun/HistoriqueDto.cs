namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Une entrée de la frise d'historique : qui (Agent), quoi (Action, Champ), quand, avant / après. Action : Creation, Modification, Suppression, Restauration.</summary>
public sealed record HistoriqueDto(long Id, string Action, string? Champ, string? AncienneValeur, string? NouvelleValeur, string? Agent, DateTimeOffset DateAction);
