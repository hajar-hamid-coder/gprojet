using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Type de trou de traçabilité (mêmes noms que l'énumération du serveur).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeTrouTracabilite
{
    ExigenceSansEcran,
    ExigenceSansEntite,
    ExigenceSansTicket,
    ExigenceSansTest,
    EcranSansExigence,
    EntiteSansExigence,
}
