using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Type d'atelier d'une session (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDAtelier
{
    Libre,
    Swot,
    CinqPourquoi,
    Persona,
    EmpathyMap,
    LeanCanvas,
    Moscow,
    PartiesPrenantes,
}
