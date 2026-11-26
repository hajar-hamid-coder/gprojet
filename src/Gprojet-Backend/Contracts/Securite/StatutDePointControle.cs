using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Verdict sur un point de contrôle.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDePointControle
{
    AVerifier,
    Conforme,
    NonConforme,
    NonApplicable,
}
