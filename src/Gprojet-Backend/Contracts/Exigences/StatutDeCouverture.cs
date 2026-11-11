using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Couverture d'une exigence : couverte (aucun trou), incomplète (au moins un trou), non concernée (statut exclu de la détection).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeCouverture
{
    Couverte,
    Incomplete,
    NonConcernee,
}
