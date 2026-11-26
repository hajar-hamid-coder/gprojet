namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Détail de sécurité d'un ticket VULNERABILITE.</summary>
public sealed record VulnerabiliteDto(
    Guid TicketId,
    Guid ProjetId,
    SourceDeVulnerabilite Source,
    string? CvssVecteur,
    decimal? CvssScore,
    CriticiteDeVulnerabilite Criticite,
    string? Cwe,
    string? Cve,
    string? Actif,
    string? Emplacement,
    string? Outil,
    DateTimeOffset DetecteeLe,
    DateOnly? EcheanceCorrection,
    DateTimeOffset? CorrigeeLe);
