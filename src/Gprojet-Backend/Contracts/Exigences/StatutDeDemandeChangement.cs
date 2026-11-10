using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Statut d'une demande de changement : Soumise, EnAnalyse (impact chiffré), puis Acceptee ou Rejetee (mêmes noms que l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDeDemandeChangement
{
    Soumise,
    EnAnalyse,
    Acceptee,
    Rejetee,
    Realisee,
}
