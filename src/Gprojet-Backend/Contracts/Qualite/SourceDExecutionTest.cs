using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Origine d'une exécution.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SourceDExecutionTest
{
    Manuelle,
    Automatique,
}
