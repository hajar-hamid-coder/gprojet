using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Planification;

/// <summary>Table planif.sprint : itération Scrum dans une phase.</summary>
public class Sprint : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public Guid PhaseId { get; set; }

    public int Numero { get; set; }

    public string Nom { get; set; } = null!;

    public string? Objectif { get; set; }

    public DateOnly DateDebut { get; set; }

    public DateOnly DateFin { get; set; }

    public StatutSprint Statut { get; set; } = StatutSprint.Planifie;

    public decimal? PointsEngages { get; set; }

    public decimal? PointsTermines { get; set; }

    public Projet Projet { get; set; } = null!;

    public Phase Phase { get; set; } = null!;
}
