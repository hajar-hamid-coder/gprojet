using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Type d'un cas de test.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeCasTest
{
    Manuel,
    Automatise,
}
