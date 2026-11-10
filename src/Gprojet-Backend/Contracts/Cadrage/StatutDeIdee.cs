using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Statut d'une idée (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeIdee
{
    Proposee,
    Retenue,
    Ecartee,
    Convertie,
}
