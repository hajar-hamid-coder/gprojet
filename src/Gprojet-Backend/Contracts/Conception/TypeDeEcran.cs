using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Conception;

/// <summary>Type d'écran (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeEcran
{
    Liste,
    Detail,
    Formulaire,
    TableauDeBord,
    Autre,
}
