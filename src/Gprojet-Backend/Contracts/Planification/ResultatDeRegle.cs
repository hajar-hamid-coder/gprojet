using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Résultat d'une exécution de règle : appliquée, refusée à l'exécution, ou arrêtée par la limite de chaînage (boucle).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ResultatDeRegle
{
    Succes,
    Echec,
    Boucle,
}
