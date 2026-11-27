namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Ticket embarqué dans un sprint ; <see cref="Points"/> est vide tant qu'il n'est pas estimé.</summary>
public sealed record SprintTicketDto(Guid TicketId, string Numero, string Titre, CategorieDeStatut Categorie, decimal? Points, DateOnly AjouteLe);
