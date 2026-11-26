using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Origine d'une vulnérabilité ; l'import accepte Sast, Dast, Dependances et Conteneurs.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SourceDeVulnerabilite
{
    Manuelle,
    Sast,
    Dast,
    Dependances,
    Conteneurs,
    Secrets,
    Pentest,
}
