using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Statut du cycle de vie d'un projet (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeProjet
{
    Brouillon,
    EnAffectation,
    EnCours,
    Suspendu,
    Cloture,
    Archive,
}
