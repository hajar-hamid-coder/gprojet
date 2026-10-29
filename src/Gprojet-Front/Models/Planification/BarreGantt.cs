using System.Text.Json.Serialization;

namespace Gprojet.Front.Models.Planification;

/// <summary>
/// Barre transmise telle quelle à Frappe Gantt (noms de propriétés attendus par la bibliothèque) : dates ISO, fin incluse,
/// avancement en %, prédécesseurs séparés par des virgules, une seule classe CSS (gp-critique, gp-jalon, gp-jalon-critique).
/// </summary>
public sealed record BarreGantt(
    string Id,
    string Name,
    string Start,
    string End,
    decimal Progress,
    string Dependencies,
    [property: JsonPropertyName("custom_class")] string? CustomClass);
