using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Type de lien d'une dépendance (mêmes noms que l'énumération de l'entité) : FD, DD, FF, DF.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeLien
{
    FinDebut,
    DebutDebut,
    FinFin,
    DebutFin,
}
