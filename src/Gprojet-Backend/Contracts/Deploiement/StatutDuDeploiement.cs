using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Deploiement;

/// <summary>Statut d'un déploiement (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDuDeploiement
{
    Planifie,
    EnCours,
    Reussi,
    Echec,
    Annule,
}
