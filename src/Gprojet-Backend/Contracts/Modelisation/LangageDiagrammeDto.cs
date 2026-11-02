using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Langage du texte d'un diagramme documentaire (mêmes noms de valeurs que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LangageDiagrammeDto
{
    Mermaid,
    PlantUml,
    Xml,
}
