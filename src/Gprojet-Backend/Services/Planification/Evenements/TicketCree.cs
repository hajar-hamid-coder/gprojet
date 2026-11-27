using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Planification.Evenements;

/// <summary>Un ticket a été créé : déclencheur TICKET_CREE du moteur d'automatisation (pas de notification propre).</summary>
public sealed record TicketCree(Guid TicketId, Guid ProjetId, Guid ActeurId) : IEvenementDomaine;
