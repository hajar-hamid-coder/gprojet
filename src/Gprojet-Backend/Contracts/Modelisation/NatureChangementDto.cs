using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Nature d'une différence entre deux versions d'un modèle.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NatureChangementDto
{
    Ajout,
    Suppression,
    Modification,
}
