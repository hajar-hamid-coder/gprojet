namespace Gprojet.Backend.Contracts.Temps;

public sealed record SaisieTempsDto(
    Guid Id,
    Guid FeuilleId,
    DateOnly DateSaisie,
    decimal DureeH,
    Guid CategorieId,
    Guid? ProjetId,
    Guid? TacheId,
    Guid? TicketId,
    string? Commentaire,
    uint Version);
