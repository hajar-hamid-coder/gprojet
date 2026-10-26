using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Mode d'enchaînement d'une phase (mêmes noms que l'énumération de l'entité : Mapperly les apparie).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ModeEnchainementPhase
{
    Sequentiel,
    Chevauchement,
    Parallele,
}
