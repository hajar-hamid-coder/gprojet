using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Statut d'une phase (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDePhase
{
    AVenir,
    EnCours,
    EnValidation,
    Validee,
    Gelee,
}
