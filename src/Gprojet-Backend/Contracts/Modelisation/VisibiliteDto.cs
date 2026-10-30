using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Visibilité d'un attribut ou d'une méthode (mêmes noms de valeurs que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum VisibiliteDto
{
    Public,
    Protege,
    Prive,
}
