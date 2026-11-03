using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Type d'élément porteur d'une différence entre deux versions d'un modèle.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeElementComparaisonDto
{
    Modele,
    Module,
    Enumeration,
    ValeurEnumeration,
    Entite,
    Attribut,
    Index,
    AttributIndex,
    Methode,
    ParametreMethode,
    Association,
    Patte,
    Diagramme,
    ElementDiagramme,
}
