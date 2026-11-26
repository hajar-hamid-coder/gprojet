using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Traitement d'une menace.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeMenace
{
    Identifiee,
    Attenuee,
    Acceptee,
    Transferee,
}
