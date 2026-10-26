using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Niveau de classification d'un projet (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ClassificationProjet
{
    Public,
    Interne,
    Confidentiel,
    DiffusionRestreinte,
}
