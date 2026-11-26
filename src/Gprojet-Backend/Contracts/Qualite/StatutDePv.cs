using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Statut du PV de recette : brouillon tant que la campagne n'est pas validée, puis validé (immuable).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutDePv
{
    Brouillon,
    Valide,
}
