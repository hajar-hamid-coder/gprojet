using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Météo d'un projet (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MeteoProjet
{
    Vert,
    Orange,
    Rouge,
}
