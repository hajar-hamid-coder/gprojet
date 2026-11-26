using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Avancement d'une checklist : terminée quand tous ses points ont un verdict.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeChecklistSecurite
{
    EnCours,
    Terminee,
}
