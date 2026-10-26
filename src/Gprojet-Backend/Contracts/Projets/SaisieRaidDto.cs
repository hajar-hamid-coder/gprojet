namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Création ou modification d'un élément RAID ; probabilité et impact (1 à 5) sont obligatoires pour un risque.</summary>
public sealed record SaisieRaidDto(
    TypeDeRaid Type,
    string Titre,
    string? Description = null,
    short? Probabilite = null,
    short? Impact = null,
    StatutDeRaid Statut = StatutDeRaid.Ouvert,
    string? PlanAction = null,
    DateOnly? Echeance = null,
    Guid? ResponsableId = null);
