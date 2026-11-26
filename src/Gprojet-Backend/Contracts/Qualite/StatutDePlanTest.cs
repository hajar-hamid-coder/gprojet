using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Statut d'un plan de test (mêmes noms que l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDePlanTest
{
    Brouillon,
    Valide,
    Archive,
}
