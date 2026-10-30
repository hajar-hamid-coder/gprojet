using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Common.Reporting;

/// <summary>Tâche non terminée confiée à l'agent courant (reste à faire en heures).</summary>
public sealed record MaTache(
    Guid TacheId,
    Guid ProjetId,
    string ProjetCode,
    string CodeWbs,
    string Titre,
    Priorite Priorite,
    decimal AvancementPct,
    decimal ResteH,
    DateOnly? DateFinPrevue);
