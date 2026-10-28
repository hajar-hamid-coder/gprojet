using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Mode d'exécution d'une tâche (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ModeDExecution
{
    Sequentielle,
    Parallele,
}
