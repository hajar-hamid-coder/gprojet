using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Catégorie d'un statut de workflow (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CategorieDeStatut
{
    AFaire,
    EnCours,
    Termine,
}
