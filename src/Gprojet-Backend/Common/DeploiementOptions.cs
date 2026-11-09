namespace Gprojet.Backend.Common;

/// <summary>Section de configuration « Deploiement » : sonde de santé des environnements (P13-T03).</summary>
public sealed class DeploiementOptions
{
    /// <summary>Période de la sonde automatique, en secondes ; 0 ou moins : sonde automatique désactivée.</summary>
    public int IntervalleSondeSecondes { get; set; } = 60;

    /// <summary>Délai maximal d'une sonde ; au-delà, l'environnement est KO.</summary>
    public int TimeoutSondeSecondes { get; set; } = 5;

    /// <summary>Autorise les cibles loopback / lien local (tests, poste de développement). Faux par défaut : protection SSRF.</summary>
    public bool AutoriserHotesLocaux { get; set; }
}
