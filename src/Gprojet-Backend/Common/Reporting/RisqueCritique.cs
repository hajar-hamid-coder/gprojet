using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Common.Reporting;

/// <summary>Risque RAID ouvert ou en cours, de criticité (probabilité × impact) au moins égale au seuil critique, d'un projet visible.</summary>
public sealed record RisqueCritique(
    Guid RisqueId,
    Guid ProjetId,
    string ProjetCode,
    string Titre,
    short Criticite,
    StatutElementRaid Statut,
    DateOnly? Echeance,
    string? ResponsableNom);
