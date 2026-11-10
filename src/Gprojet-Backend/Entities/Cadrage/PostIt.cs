using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Cadrage;

/// <summary>Table cadrage.post_it : post-it d'une session d'atelier (auteur masqué à l'affichage en mode anonyme).</summary>
public class PostIt : EntiteAuditable
{
    public Guid SessionId { get; set; }

    public Guid? AuteurId { get; set; }

    public string Libelle { get; set; } = null!;

    public string? Groupe { get; set; }

    public decimal PositionX { get; set; }

    public decimal PositionY { get; set; }

    public SessionAtelier Session { get; set; } = null!;

    public Agent? Auteur { get; set; }
}
