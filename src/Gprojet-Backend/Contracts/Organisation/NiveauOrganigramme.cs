using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Organisation;

/// <summary>Niveau d'une entité organisationnelle (même noms que l'énumération de l'entité : Mapperly les apparie).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NiveauOrganigramme
{
    Direction,
    Division,
    Service,
}
