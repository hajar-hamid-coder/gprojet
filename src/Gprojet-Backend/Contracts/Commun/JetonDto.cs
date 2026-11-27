namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Jeton d'accès personnel tel que listé : jamais sa valeur, seulement son préfixe d'identification.</summary>
public sealed record JetonDto(Guid Id, string Nom, string Prefixe, PorteeJeton Portee, DateTimeOffset ExpireLe, DateTimeOffset? RevoqueLe, DateTimeOffset CreeLe);
