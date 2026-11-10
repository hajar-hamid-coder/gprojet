namespace Gprojet.Backend.Entities.Conception;

/// <summary>Table conception.action_ecran : action d'un écran (endpoint API appelé, message, écran cible).</summary>
public class ActionEcran : EntiteAuditable
{
    public Guid EcranId { get; set; }

    public short Ordre { get; set; }

    public string Libelle { get; set; } = null!;

    public TypeAction TypeAction { get; set; }

    public string? EndpointApi { get; set; }

    public string? Message { get; set; }

    public Guid? EcranCibleId { get; set; }

    public Ecran Ecran { get; set; } = null!;

    public Ecran? EcranCible { get; set; }
}
