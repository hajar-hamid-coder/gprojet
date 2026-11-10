using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Exigences;

/// <summary>Table exigences.terme_glossaire : terme du glossaire métier d'un projet.</summary>
public class TermeGlossaire : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public string Terme { get; set; } = null!;

    public string Definition { get; set; } = null!;

    public string? Synonymes { get; set; }

    public Projet Projet { get; set; } = null!;
}
