using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Exigences;

/// <summary>Table exigences.regle_gestion : règle de gestion référencée par projet (RG-001).</summary>
public class RegleGestion : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public int Numero { get; set; }

    public string Titre { get; set; } = null!;

    public string Description { get; set; } = null!;

    public Projet Projet { get; set; } = null!;
}
