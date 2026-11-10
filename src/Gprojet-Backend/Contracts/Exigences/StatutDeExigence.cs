using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Statut d'une exigence (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeExigence
{
    Brouillon,
    AValider,
    Validee,
    Rejetee,
    Obsolete,
}
