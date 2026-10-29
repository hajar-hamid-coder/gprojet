using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Verdict du taux d'occupation (mêmes noms que l'énumération du service).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDOccupation
{
    Ok,
    Surcharge,
    SousCharge,
}
