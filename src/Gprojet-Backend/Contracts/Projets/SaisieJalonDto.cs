namespace Gprojet.Backend.Contracts.Projets;

/// <summary>
/// Création ou modification d'un jalon. <see cref="Annule"/> force ANNULE ; sinon une date réelle le rend ATTEINT ;
/// sinon le statut se déduit de la date prévue (EN_RETARD si dépassée).
/// </summary>
public sealed record SaisieJalonDto(
    string Libelle,
    DateOnly DatePrevue,
    Guid? PhaseId = null,
    DateOnly? DateReelle = null,
    bool Annule = false);
