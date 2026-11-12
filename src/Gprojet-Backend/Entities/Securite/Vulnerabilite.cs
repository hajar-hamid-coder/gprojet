using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Securite;

/// <summary>Table securite.vulnerabilite : détail 1:1 d'un ticket VULNERABILITE (CVSS, CWE, CVE, actif, échéance de correction), dédoublonné à l'import par empreinte.</summary>
public class Vulnerabilite : EntiteAuditable
{
    public Guid TicketId { get; set; }

    public Guid ProjetId { get; set; }

    public SourceVulnerabilite Source { get; set; } = SourceVulnerabilite.Manuelle;

    public string? CvssVecteur { get; set; }

    public decimal? CvssScore { get; set; }

    public CriticiteVulnerabilite Criticite { get; set; } = CriticiteVulnerabilite.Moyenne;

    public string? Cwe { get; set; }

    public string? Cve { get; set; }

    public string? Actif { get; set; }

    public string? Emplacement { get; set; }

    public string? Outil { get; set; }

    public string? Empreinte { get; set; }

    public DateTimeOffset DetecteeLe { get; set; }

    /// <summary>SLA de correction selon la criticité.</summary>
    public DateOnly? EcheanceCorrection { get; set; }

    public DateTimeOffset? CorrigeeLe { get; set; }

    public Ticket Ticket { get; set; } = null!;

    public Projet Projet { get; set; } = null!;
}
