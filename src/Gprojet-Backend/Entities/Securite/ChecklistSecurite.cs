using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Securite;

/// <summary>Table securite.checklist_securite : checklist de sécurité d'un projet (OWASP Top 10, ASVS, référentiel national), rattachée à une phase.</summary>
public class ChecklistSecurite : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public Guid? PhaseId { get; set; }

    public ReferentielSecurite Referentiel { get; set; }

    public string Titre { get; set; } = null!;

    public StatutChecklistSecurite Statut { get; set; } = StatutChecklistSecurite.EnCours;

    public Projet Projet { get; set; } = null!;

    public Phase? Phase { get; set; }

    public ICollection<PointControle> Points { get; } = [];
}
