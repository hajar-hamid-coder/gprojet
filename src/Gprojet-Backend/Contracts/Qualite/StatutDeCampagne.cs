using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Statut d'une campagne de recette.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeCampagne
{
    Planifiee,
    EnCours,
    Terminee,
    Validee,
}
