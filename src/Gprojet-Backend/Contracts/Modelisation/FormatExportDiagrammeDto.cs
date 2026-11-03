using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Formats d'export produits par le serveur (le PNG se fait dans le navigateur, depuis le canevas).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FormatExportDiagrammeDto
{
    Svg,
    Pdf,
}
