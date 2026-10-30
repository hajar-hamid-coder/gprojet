using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Statut d'un modèle de domaine (mêmes noms de valeurs que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutModeleDto
{
    Brouillon,
    EnValidation,
    Valide,
    Fige,
}
