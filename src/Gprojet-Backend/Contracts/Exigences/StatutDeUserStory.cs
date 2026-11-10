using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Statut d'une user story (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeUserStory
{
    Brouillon,
    Prete,
    Realisee,
    Abandonnee,
}
