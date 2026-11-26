using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Niveau de risque (probabilité x impact).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NiveauDeRisque
{
    Faible,
    Moyen,
    Eleve,
    Critique,
}
