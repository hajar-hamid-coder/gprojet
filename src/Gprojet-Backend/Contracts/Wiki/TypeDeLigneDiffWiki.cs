using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Wiki;

/// <summary>Sort d'une ligne entre deux versions.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeLigneDiffWiki
{
    Identique,
    Ajoutee,
    Supprimee,
}
