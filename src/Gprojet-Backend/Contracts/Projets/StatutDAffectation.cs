using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Statut d'une affectation (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDAffectation
{
    EnAttente,
    Acceptee,
    Renvoyee,
    Annulee,
}
