using System.Text.Json;
using System.Text.Json.Serialization;

using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Common.Modelisation;

/// <summary>Contenu jsonb d'un diagramme documentaire : langage du texte source et liens vers des tickets / exigences.</summary>
public sealed record ContenuDiagramme(LangageDiagramme Langage, IReadOnlyList<CibleLienDiagramme> Liens)
{
    private static readonly JsonSerializerOptions Options = new() { Converters = { new JsonStringEnumConverter() } };

    public static ContenuDiagramme Lire(string? json) =>
        string.IsNullOrWhiteSpace(json) ? new(LangageDiagramme.Mermaid, []) : JsonSerializer.Deserialize<ContenuDiagramme>(json, Options)!;

    public string Ecrire() => JsonSerializer.Serialize(this, Options);
}
