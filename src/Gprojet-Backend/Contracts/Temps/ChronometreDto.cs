namespace Gprojet.Backend.Contracts.Temps;

public sealed record ChronometreDto(Guid Id, Guid TicketId, Guid TacheId, Guid ProjetId, Guid CategorieId, DateTimeOffset Debut);
