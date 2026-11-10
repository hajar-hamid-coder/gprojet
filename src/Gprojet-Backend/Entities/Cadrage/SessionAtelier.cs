using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Cadrage;

/// <summary>Table cadrage.session_atelier : session d'atelier (brainstorming animé : modèle, minuteur, mode anonyme).</summary>
public class SessionAtelier : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public string Titre { get; set; } = null!;

    public TypeAtelier TypeAtelier { get; set; } = TypeAtelier.Libre;

    public StatutSessionAtelier Statut { get; set; } = StatutSessionAtelier.Planifiee;

    public Guid? AnimateurId { get; set; }

    public DateTimeOffset? DebutLe { get; set; }

    public DateTimeOffset? FinLe { get; set; }

    public short? DureeMinuteurMin { get; set; }

    public bool EstAnonyme { get; set; }

    public Projet Projet { get; set; } = null!;

    public Agent? Animateur { get; set; }
}
