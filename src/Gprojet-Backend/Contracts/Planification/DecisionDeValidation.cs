using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Décision d'un niveau du circuit de validation de phase (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DecisionDeValidation
{
    EnAttente,
    Approuvee,
    Rejetee,
}
