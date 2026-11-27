using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Déclencheur d'une règle d'automatisation (« Quand ») : création d'un ticket, changement de son statut, ou ticket resté trop longtemps dans son statut (contrôle quotidien).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DeclencheurDeRegle
{
    TicketCree,
    TicketStatutModifie,
    TicketInactif,
}
