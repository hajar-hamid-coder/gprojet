using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Qualite;

/// <summary>Table qualite.cas_test : cas de test d'un plan (manuel ou automatisé), lié à l'exigence couverte, numéroté par projet (CT-001).</summary>
public class CasTest : EntiteAuditable
{
    public Guid PlanTestId { get; set; }

    public Guid ProjetId { get; set; }

    public int Numero { get; set; }

    public string Titre { get; set; } = null!;

    public string? Preconditions { get; set; }

    /// <summary>Une étape par ligne (exécution pas à pas).</summary>
    public string? Etapes { get; set; }

    public string? ResultatAttendu { get; set; }

    public Priorite Priorite { get; set; } = Priorite.Normale;

    public TypeCasTest TypeCas { get; set; } = TypeCasTest.Manuel;

    /// <summary>Nom du test dans les rapports JUnit (classname.name) ; obligatoire pour un cas automatisé.</summary>
    public string? NomAutomatise { get; set; }

    public StatutCasTest Statut { get; set; } = StatutCasTest.Actif;

    public Guid? ExigenceId { get; set; }

    public Guid? CritereAcceptationId { get; set; }

    public PlanTest PlanTest { get; set; } = null!;

    public Projet Projet { get; set; } = null!;

    public Exigence? Exigence { get; set; }

    public CritereAcceptation? CritereAcceptation { get; set; }
}
