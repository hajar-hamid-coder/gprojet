using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Conception;

/// <summary>Type d'action d'un écran (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeAction
{
    Creer,
    Modifier,
    Supprimer,
    Valider,
    Exporter,
    Naviguer,
    Autre,
}
