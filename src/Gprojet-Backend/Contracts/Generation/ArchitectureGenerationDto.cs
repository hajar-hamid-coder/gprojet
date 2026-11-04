using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Architecture du code généré.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ArchitectureGenerationDto
{
    CouchesGp,
}
