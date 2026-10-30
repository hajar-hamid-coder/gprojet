using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Règle de suppression d'une association (mêmes noms de valeurs que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RegleSuppressionDto
{
    Cascade,
    Restrict,
    SetNull,
}
