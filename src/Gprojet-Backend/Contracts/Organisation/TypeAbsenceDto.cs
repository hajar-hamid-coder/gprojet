using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Organisation;

/// <summary>Types d'absence (mêmes noms que l'énumération de l'entité, qui reflète le CHECK de org.absence.type).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeAbsenceDto
{
    Conge,
    Maladie,
    Formation,
    Mission,
    Autre,
}
