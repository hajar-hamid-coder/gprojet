using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Granularité d'une ligne du plan de charge (mêmes noms que l'énumération du service).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NiveauDePlanCharge
{
    Agent,
    Service,
    Division,
    Direction,
}
