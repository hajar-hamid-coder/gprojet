using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Statut d'une exécution de cas de test.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDExecutionTest
{
    NonExecute,
    Passe,
    Echec,
    Bloque,
    NonApplicable,
}
