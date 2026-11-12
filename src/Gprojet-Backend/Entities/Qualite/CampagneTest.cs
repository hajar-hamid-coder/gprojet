using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Qualite;

/// <summary>Table qualite.campagne_test : campagne de recette d'un plan pour une version et un environnement (VABF, VSR…), numérotée par projet (CAM-001) ; porte la validation métier du PV.</summary>
public class CampagneTest : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public Guid PlanTestId { get; set; }

    public int Numero { get; set; }

    public string Titre { get; set; } = null!;

    public TypeCampagne TypeCampagne { get; set; } = TypeCampagne.Vabf;

    public string Version { get; set; } = null!;

    public Guid? EnvironnementId { get; set; }

    public StatutCampagne Statut { get; set; } = StatutCampagne.Planifiee;

    public DateTimeOffset? DebutLe { get; set; }

    public DateTimeOffset? FinLe { get; set; }

    public string? Reserves { get; set; }

    public Guid? ValideParId { get; set; }

    public DateTimeOffset? ValideLe { get; set; }

    public Projet Projet { get; set; } = null!;

    public PlanTest PlanTest { get; set; } = null!;

    public Environnement? Environnement { get; set; }

    public Agent? ValidePar { get; set; }

    public ICollection<ExecutionTest> Executions { get; } = [];
}
