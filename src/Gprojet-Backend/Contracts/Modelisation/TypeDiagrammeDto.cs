using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Type d'un diagramme (mêmes noms de valeurs que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDiagrammeDto
{
    Mcd,
    Classes,
    Mld,
    Sequence,
    CasUtilisation,
    Activite,
    Etats,
    Composants,
    Deploiement,
    Bpmn,
    C4,
}
