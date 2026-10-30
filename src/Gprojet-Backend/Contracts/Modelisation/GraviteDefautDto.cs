using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Gravité d'un défaut de cohérence : une erreur empêche la génération, un avertissement la dégrade.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GraviteDefautDto
{
    Erreur,
    Avertissement,
}
