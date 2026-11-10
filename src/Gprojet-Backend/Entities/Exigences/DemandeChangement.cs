using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Exigences;

/// <summary>Table exigences.demande_changement : demande de changement (analyse d'impact en jours-homme, décision motivée), numérotée par projet (DC-001).</summary>
public class DemandeChangement : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public int Numero { get; set; }

    public string Titre { get; set; } = null!;

    public string Description { get; set; } = null!;

    public Guid? ExigenceId { get; set; }

    public Guid DemandeurId { get; set; }

    public string? AnalyseImpact { get; set; }

    public decimal? ImpactChargeJh { get; set; }

    /// <summary>Champs de l'exigence que la demande modifie (null = inchangé).</summary>
    public string? TitrePropose { get; set; }

    public string? DescriptionProposee { get; set; }

    public StatutDemandeChangement Statut { get; set; } = StatutDemandeChangement.Soumise;

    public Guid? DecideurId { get; set; }

    public DateTimeOffset? DecideLe { get; set; }

    public string? MotifDecision { get; set; }

    public Projet Projet { get; set; } = null!;

    public Exigence? Exigence { get; set; }

    public Agent Demandeur { get; set; } = null!;

    public Agent? Decideur { get; set; }
}
