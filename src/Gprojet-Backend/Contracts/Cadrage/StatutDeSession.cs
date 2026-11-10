using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Statut d'une session d'atelier (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeSession
{
    Planifiee,
    EnCours,
    Terminee,
}
