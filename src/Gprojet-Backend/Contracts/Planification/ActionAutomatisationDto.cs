namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Action d'une règle, en saisie comme en lecture : seul le paramètre du type est renseigné (<see cref="AgentId"/> pour Assigner,
/// <see cref="StatutId"/> pour ChangerStatut, <see cref="Destinataire"/> pour Notifier, aucun pour Escalader).
/// </summary>
public sealed record ActionAutomatisationDto(ActionDeRegle Type, Guid? AgentId = null, Guid? StatutId = null, DestinataireDeRegle? Destinataire = null);
