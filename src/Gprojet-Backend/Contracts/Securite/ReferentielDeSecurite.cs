using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Référentiel d'une checklist de sécurité (modèles fournis : OWASP Top 10 et ASVS).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReferentielDeSecurite
{
    OwaspTop10,
    Asvs,
    National,
    Autre,
}
