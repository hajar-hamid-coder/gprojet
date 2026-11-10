using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Type d'exigence (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeExigence
{
    Fonctionnelle,
    NonFonctionnelle,
}
