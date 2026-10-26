using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Statut d'un jalon (mêmes noms que l'énumération de l'entité). EnRetard est calculé à la lecture.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeJalon
{
    AVenir,
    Atteint,
    EnRetard,
    Annule,
}
