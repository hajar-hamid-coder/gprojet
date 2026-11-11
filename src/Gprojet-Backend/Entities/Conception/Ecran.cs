using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Conception;

/// <summary>Table conception.ecran : écran de l'application conçue (inventaire par module), numéroté par projet (ECR-001).</summary>
public class Ecran : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public int Numero { get; set; }

    public string Nom { get; set; } = null!;

    public string? ModuleFonctionnel { get; set; }

    public string? Description { get; set; }

    public string? ProfilsAutorises { get; set; }

    public TypeEcran TypeEcran { get; set; } = TypeEcran.Formulaire;

    public StatutEcran Statut { get; set; } = StatutEcran.Brouillon;

    public Guid? EntiteId { get; set; }

    public Projet Projet { get; set; } = null!;

    public Entite? Entite { get; set; }

    public ICollection<ChampEcran> Champs { get; } = [];

    public ICollection<ActionEcran> Actions { get; } = [];
}
