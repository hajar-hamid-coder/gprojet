using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Priorité d'un projet (mêmes noms que l'énumération de l'entité : Mapperly les apparie).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PrioriteProjet
{
    Basse,
    Normale,
    Haute,
    Critique,
}
