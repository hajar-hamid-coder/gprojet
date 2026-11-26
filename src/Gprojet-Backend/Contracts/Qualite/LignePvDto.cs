namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Un cas du PV avec son dernier résultat dans la campagne.</summary>
public sealed record LignePvDto(
    Guid CasTestId,
    string Code,
    string Titre,
    StatutDExecutionTest Resultat,
    DateTimeOffset? ExecuteLe,
    short? EtapeEnEchec,
    string? Commentaire,
    Guid? TicketId);
