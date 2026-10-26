using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Type d'élément du registre RAID (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeRaid
{
    Risque,
    Action,
    Probleme,
    Decision,
}
