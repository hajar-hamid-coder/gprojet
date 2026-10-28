using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Statut d'un livrable (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeLivrable
{
    AProduire,
    EnCours,
    Livre,
    Valide,
    Rejete,
}
