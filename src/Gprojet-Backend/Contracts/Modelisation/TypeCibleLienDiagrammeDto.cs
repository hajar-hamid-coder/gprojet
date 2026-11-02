using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Objet référencé par un diagramme documentaire. Les exigences n'ont pas encore de module : leur lien est refusé (422).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeCibleLienDiagrammeDto
{
    Ticket,
    Exigence,
}
