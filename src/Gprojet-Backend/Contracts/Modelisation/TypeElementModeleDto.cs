using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Élément du métamodèle visé par un défaut de cohérence.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeElementModeleDto
{
    Entite,
    Attribut,
    Association,
    Patte,
    Enumeration,
}
