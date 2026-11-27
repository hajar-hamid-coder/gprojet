using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Nature d'un point de rétrospective (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDePointRetrospective
{
    Bien,
    AAmeliorer,
    Action,
}
