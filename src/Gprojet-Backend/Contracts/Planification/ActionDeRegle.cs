using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Action d'une règle d'automatisation (« Alors ») ; Escalader relève la priorité d'un cran et alerte le chef de projet.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ActionDeRegle
{
    Assigner,
    Notifier,
    ChangerStatut,
    Escalader,
}
