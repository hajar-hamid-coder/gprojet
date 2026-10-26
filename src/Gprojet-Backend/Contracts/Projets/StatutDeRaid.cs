using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Statut d'un élément RAID (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeRaid
{
    Ouvert,
    EnCours,
    Clos,
    Annule,
}
