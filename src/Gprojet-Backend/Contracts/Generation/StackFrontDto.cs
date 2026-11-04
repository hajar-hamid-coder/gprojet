using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Pile front de la configuration de génération.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StackFrontDto
{
    BlazorWasm,
}
