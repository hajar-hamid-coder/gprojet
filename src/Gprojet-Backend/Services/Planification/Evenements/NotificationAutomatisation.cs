using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Planification.Evenements;

/// <summary>Action NOTIFIER ou ESCALADER d'une règle d'automatisation : notification à <see cref="DestinataireId"/>, membre ou chef du projet.</summary>
public sealed record NotificationAutomatisation(Guid ProjetId, Guid TicketId, Guid DestinataireId, bool Escalade) : IEvenementDomaine;
