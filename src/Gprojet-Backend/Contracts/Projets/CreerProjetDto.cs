namespace Gprojet.Backend.Contracts.Projets;

/// <summary>
/// Le créateur est l'utilisateur courant. <see cref="EntiteId"/> = entité au nom de laquelle il crée : déduite s'il n'en a
/// qu'une (entité dirigée ou déléguée avec le droit de création), obligatoire sinon. Code, statut et phases sont calculés.
/// </summary>
public sealed record CreerProjetDto(
    string Intitule,
    Guid TypeProjetId,
    string? Description = null,
    string? Objectifs = null,
    string? Perimetre = null,
    PrioriteProjet Priorite = PrioriteProjet.Normale,
    ClassificationProjet Classification = ClassificationProjet.Interne,
    DateOnly? DateDebutPrevue = null,
    DateOnly? DateFinPrevue = null,
    Guid? EntiteId = null);
