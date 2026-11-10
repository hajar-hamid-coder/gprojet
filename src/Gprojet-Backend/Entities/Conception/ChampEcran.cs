using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Entities.Conception;

/// <summary>Table conception.champ_ecran : champ d'un écran (type, obligatoire, validation, source, attribut du modèle).</summary>
public class ChampEcran : EntiteAuditable
{
    public Guid EcranId { get; set; }

    public short Ordre { get; set; }

    public string Libelle { get; set; } = null!;

    public string NomTechnique { get; set; } = null!;

    public TypeChamp TypeChamp { get; set; } = TypeChamp.Texte;

    public bool EstObligatoire { get; set; }

    public string? RegleValidation { get; set; }

    public string? Source { get; set; }

    public Guid? AttributId { get; set; }

    public Ecran Ecran { get; set; } = null!;

    public Attribut? Attribut { get; set; }
}
