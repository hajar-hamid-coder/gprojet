namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Planning d'une tâche calculé par le chemin critique : dates prévues (jours ouvrés), marges totale et libre en jours ouvrés,
/// criticité (marge totale nulle ou négative). Fin prévue du projet = plus grande <see cref="DateFinPrevue"/>.
/// </summary>
public sealed record PlanningTacheDto(
    Guid Id,
    Guid ProjetId,
    Guid PhaseId,
    string CodeWbs,
    string Titre,
    DateOnly? DateDebutPrevue,
    DateOnly? DateFinPrevue,
    decimal? MargeTotaleJ,
    decimal? MargeLibreJ,
    bool EstCritique);
