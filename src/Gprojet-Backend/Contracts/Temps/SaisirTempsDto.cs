namespace Gprojet.Backend.Contracts.Temps;

/// <summary>
/// Création ou modification d'une saisie. Le projet est déduit de la tâche (jamais fourni). <c>Version</c> n'est lue qu'à la modification.
/// </summary>
public sealed record SaisirTempsDto(
    DateOnly DateSaisie,
    decimal DureeH,
    Guid CategorieId,
    Guid? TacheId,
    Guid? TicketId,
    string? Commentaire,
    uint Version);
