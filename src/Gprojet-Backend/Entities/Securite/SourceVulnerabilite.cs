namespace Gprojet.Backend.Entities.Securite;

/// <summary>CHECK IN de securite.vulnerabilite.source.</summary>
public enum SourceVulnerabilite
{
    Manuelle,
    Sast,
    Dast,
    Dependances,
    Conteneurs,
    Secrets,
    Pentest,
}
