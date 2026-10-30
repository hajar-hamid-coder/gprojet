namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Tâche critique et/ou bloquée par des tickets bloquants ouverts.</summary>
public sealed record TacheASurveillerDto(
    Guid TacheId,
    Guid ProjetId,
    string ProjetCode,
    string CodeWbs,
    string Titre,
    bool EstCritique,
    int NbTicketsBloquants,
    DateOnly? DateFinPrevue,
    string? ResponsableNom);
