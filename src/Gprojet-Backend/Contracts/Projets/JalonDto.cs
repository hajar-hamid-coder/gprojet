namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Jalon d'un projet ; <see cref="Statut"/> est la valeur calculée à la date de la lecture.</summary>
public sealed record JalonDto(
    Guid Id,
    Guid ProjetId,
    Guid? PhaseId,
    string Libelle,
    DateOnly DatePrevue,
    DateOnly? DateReelle,
    StatutDeJalon Statut,
    uint Version);
