using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Conception;

/// <summary>Statut d'un écran (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeEcran
{
    Brouillon,
    AValider,
    Valide,
}
