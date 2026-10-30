using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Tâche de l'agent ; le reste à faire est en jours-homme.</summary>
public sealed record MaTacheDto(
    Guid TacheId,
    Guid ProjetId,
    string ProjetCode,
    string CodeWbs,
    string Titre,
    PrioriteProjet Priorite,
    decimal AvancementPct,
    decimal ResteJ,
    DateOnly? DateFinPrevue);
