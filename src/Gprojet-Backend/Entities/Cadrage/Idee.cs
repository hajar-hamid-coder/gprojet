using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Cadrage;

/// <summary>Table cadrage.idee : idée de projet (fiche de cadrage), numérotée par projet (IDE-001).</summary>
public class Idee : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public int Numero { get; set; }

    public string Titre { get; set; } = null!;

    public string? Contexte { get; set; }

    public string? Problematique { get; set; }

    public string? Objectifs { get; set; }

    public string? Beneficiaires { get; set; }

    public string? ContraintesReglementaires { get; set; }

    public StatutIdee Statut { get; set; } = StatutIdee.Proposee;

    public short? Valeur { get; set; }

    public short? Effort { get; set; }

    public Guid? AuteurId { get; set; }

    public Projet Projet { get; set; } = null!;

    public Agent? Auteur { get; set; }
}
