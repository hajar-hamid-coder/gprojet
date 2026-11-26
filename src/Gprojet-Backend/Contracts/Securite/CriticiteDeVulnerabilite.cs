using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Criticité d'une vulnérabilité (SLA de correction associé).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CriticiteDeVulnerabilite
{
    Aucune,
    Faible,
    Moyenne,
    Elevee,
    Critique,
}
