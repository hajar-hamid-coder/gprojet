namespace Gprojet.Backend.Common.Reporting;

/// <summary>
/// Délais de réponse d'une entité du périmètre aux affectations qu'elle a reçues (ACCEPTEE ou RENVOYEE), en jours calendaires
/// (fuseau métier) ; <paramref name="EnAttente"/> : affectations actives encore sans réponse.
/// </summary>
public sealed record DelaiAffectation(
    Guid EntiteId,
    string Libelle,
    int EnAttente,
    int Repondues,
    decimal? DelaiMoyenJours,
    int? DelaiMaxJours);
