using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Type d'une campagne de recette.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeCampagne
{
    Vabf,
    Vsr,
    NonRegression,
    Autre,
}
