using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Deploiement;

/// <summary>Type d'environnement d'un projet (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeEnvironnement
{
    Dev,
    Recette,
    Preprod,
    Prod,
}
