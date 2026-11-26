using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Couverture d'une exigence par les tests : NonCouverte (aucun cas actif), NonExecutee, EnEchec (un dernier résultat en échec ou bloqué), Passee (tous les derniers résultats passés).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeCouvertureTest
{
    NonCouverte,
    NonExecutee,
    EnEchec,
    Passee,
}
