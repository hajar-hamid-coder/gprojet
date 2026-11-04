using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Un template est rendu une fois par entité, par module ou pour tout le modèle.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PorteeTemplateDto
{
    Entite,
    Module,
    Modele,
}
