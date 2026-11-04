using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Statut d'une exécution de génération.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutExecutionDto
{
    EnCours,
    Succes,
    Echec,
}
