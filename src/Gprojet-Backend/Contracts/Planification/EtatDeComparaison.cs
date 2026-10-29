using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Situation d'une tâche (ou d'une phase) entre la baseline et le planning actuel (mêmes noms que l'énumération du service).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EtatDeComparaison
{
    Presente,
    Ajoutee,
    Supprimee,
}
