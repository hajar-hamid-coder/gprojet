using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Nature de l'élément sémantique placé sur un diagramme (mêmes noms de valeurs que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeElementDiagrammeDto
{
    Entite,
    Association,
    Enumeration,
    Table,
    Note,
}
