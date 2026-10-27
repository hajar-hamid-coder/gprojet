namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Élément du registre RAID ; <see cref="Criticite"/> = probabilité × impact, calculée par la base. <see cref="ResponsableLibelle"/> (« Prénom Nom ») n'est renseigné que dans la liste.</summary>
public sealed record ElementRaidDto(
    Guid Id,
    Guid ProjetId,
    TypeDeRaid Type,
    string Titre,
    string? Description,
    short? Probabilite,
    short? Impact,
    short? Criticite,
    StatutDeRaid Statut,
    string? PlanAction,
    DateOnly? Echeance,
    Guid? ResponsableId,
    uint Version,
    string? ResponsableLibelle = null);
