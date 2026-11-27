using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Commun;

/// <summary>
/// Table commun.jeton_acces : jeton d'accès personnel à l'API publique. Seule l'empreinte SHA-256 de la valeur est conservée ;
/// le jeton ne donne jamais plus que les droits (et le périmètre) de l'agent propriétaire.
/// </summary>
public class JetonAcces : EntiteAuditable
{
    public Guid AgentId { get; set; }

    public string Nom { get; set; } = null!;

    /// <summary>Début de la valeur, non secret : sert à reconnaître le jeton dans la liste.</summary>
    public string Prefixe { get; set; } = null!;

    /// <summary>SHA-256 de la valeur, en hexadécimal minuscule.</summary>
    public string Empreinte { get; set; } = null!;

    public PorteeJetonAcces Portee { get; set; }

    public DateTimeOffset ExpireLe { get; set; }

    public DateTimeOffset? RevoqueLe { get; set; }

    public Agent Agent { get; set; } = null!;
}
