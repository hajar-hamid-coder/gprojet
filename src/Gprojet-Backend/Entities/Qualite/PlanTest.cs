using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Qualite;

/// <summary>Table qualite.plan_test : plan de test (cahier de recette) d'un projet, numéroté par projet (PT-001).</summary>
public class PlanTest : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public int Numero { get; set; }

    public string Titre { get; set; } = null!;

    public string? Description { get; set; }

    public string? VersionCible { get; set; }

    public StatutPlanTest Statut { get; set; } = StatutPlanTest.Brouillon;

    public Projet Projet { get; set; } = null!;

    public ICollection<CasTest> Cas { get; } = [];
}
