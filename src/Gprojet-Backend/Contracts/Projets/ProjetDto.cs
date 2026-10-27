namespace Gprojet.Backend.Contracts.Projets;

/// <summary>
/// Projet et ses phases par ordre croissant. <see cref="EntitePorteuseId"/> est vide tant que le projet attend son affectation.
/// <see cref="PeutEcrireSuivi"/> et <see cref="PeutGererEquipe"/> (calculés pour l'utilisateur courant, renseignés par la lecture d'un projet) indiquent s'il peut écrire jalons et RAID, ou gérer l'équipe ; le serveur reste l'autorité.
/// </summary>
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
    uint Version,
    bool PeutEcrireSuivi = false,
    bool PeutGererEquipe = false);
