using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Statut d'un cas de test.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeCasTest
{
    Actif,
    Obsolete,
}
