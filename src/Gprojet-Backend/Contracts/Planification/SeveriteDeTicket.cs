using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Sévérité d'un ticket (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SeveriteDeTicket
{
    Mineure,
    Majeure,
    Critique,
    Bloquante,
}
