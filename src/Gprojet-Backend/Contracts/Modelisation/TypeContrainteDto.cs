using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeContrainteDto
{
    Unique,
    Check,
}
