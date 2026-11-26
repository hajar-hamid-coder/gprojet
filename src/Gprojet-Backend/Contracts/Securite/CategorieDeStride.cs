using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Catégorie STRIDE d'une menace.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CategorieDeStride
{
    Usurpation,
    Alteration,
    Repudiation,
    Divulgation,
    DeniDeService,
    ElevationPrivileges,
}
