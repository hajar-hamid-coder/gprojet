using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Stéréotype d'une entité (mêmes noms de valeurs que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StereotypeDto
{
    Entite,
    Referentiel,
    Valeur,
    Interface,
}
