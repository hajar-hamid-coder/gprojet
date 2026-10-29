using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Statut d'une feuille de temps (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeFeuilleTemps
{
    Brouillon,
    Soumise,
    Validee,
    Rejetee,
    Verrouillee,
}
