using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Destinataire de l'action Notifier, toujours une personne du ticket ou du projet.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DestinataireDeRegle
{
    ChefProjet,
    Assigne,
    Rapporteur,
}
