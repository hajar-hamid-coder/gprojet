namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Projet et ses phases par ordre croissant. <see cref="EntitePorteuseId"/> est vide tant que le projet attend son affectation.</summary>
public sealed record ProjetDto(
    Guid Id,
    string Code,
    string Intitule,
    string? Description,
    string? Objectifs,
    string? Perimetre,
    Guid TypeProjetId,
    PrioriteProjet Priorite,
    StatutDeProjet Statut,
    ClassificationProjet Classification,
    Guid CreateurId,
    Guid EntiteCreatriceId,
    Guid? EntitePorteuseId,
    Guid? ChefProjetId,
    DateOnly? DateDebutPrevue,
    DateOnly? DateFinPrevue,
    IReadOnlyList<PhaseProjetDto> Phases,
    uint Version);
