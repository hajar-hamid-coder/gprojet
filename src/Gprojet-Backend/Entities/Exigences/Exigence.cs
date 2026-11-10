using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Exigences;

/// <summary>Table exigences.exigence : exigence fonctionnelle ou non fonctionnelle, numérotée par projet (EXG-001).</summary>
public class Exigence : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public int Numero { get; set; }

    public TypeExigence TypeExigence { get; set; }

    public string Titre { get; set; } = null!;

    public string? Description { get; set; }

    public PrioriteExigence Priorite { get; set; } = PrioriteExigence.Should;

    public string? Source { get; set; }

    public StatutExigence Statut { get; set; } = StatutExigence.Brouillon;

    public Guid? IdeeId { get; set; }

    public Guid? PostItId { get; set; }

    public Guid? ValideParId { get; set; }

    public DateTimeOffset? ValideLe { get; set; }

    /// <summary>Version de l'exigence (1 à la création) ; un changement accepté crée la version suivante sous le même numéro.</summary>
    public int Version { get; set; } = 1;

    public Guid? VersionPrecedenteId { get; set; }

    /// <summary>Une seule version courante par numéro ; les anciennes sont conservées en lecture seule.</summary>
    public bool EstCourante { get; set; } = true;

    public Projet Projet { get; set; } = null!;

    public Idee? Idee { get; set; }

    public PostIt? PostIt { get; set; }

    public Agent? ValidePar { get; set; }
}
