namespace Gprojet.Backend.Common.Reporting;

/// <summary>Tâche non terminée qui est critique (chemin critique) et/ou bloquée par au moins un ticket bloquant ouvert.</summary>
public sealed record TacheASurveiller(
    Guid TacheId,
    Guid ProjetId,
    string ProjetCode,
    string CodeWbs,
    string Titre,
    bool EstCritique,
    int NbTicketsBloquants,
    DateOnly? DateFinPrevue,
    string? ResponsableNom);
