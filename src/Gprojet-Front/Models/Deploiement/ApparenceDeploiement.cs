using Gprojet.Backend.Contracts.Deploiement;

namespace Gprojet.Front.Models.Deploiement;

/// <summary>Présentation des statuts de déploiement et de la santé d'un environnement : classe de badge de la charte et icône. L'état reste porté par le libellé, jamais par la seule couleur.</summary>
public static class ApparenceDeploiement
{
    public static string Classe(StatutDuDeploiement s) => s switch
    {
        StatutDuDeploiement.Reussi => "termine",
        StatutDuDeploiement.Echec => "urgent",
        StatutDuDeploiement.EnCours => "en-cours",
        StatutDuDeploiement.Planifie => "en-attente",
        _ => "annule",
    };

    public static string Icone(StatutDuDeploiement s) => s switch
    {
        StatutDuDeploiement.Reussi => "fa-circle-check",
        StatutDuDeploiement.Echec => "fa-circle-xmark",
        StatutDuDeploiement.EnCours => "fa-spinner",
        StatutDuDeploiement.Planifie => "fa-hourglass-half",
        _ => "fa-ban",
    };

    public static string Classe(EtatDeSante s) => s switch
    {
        EtatDeSante.Ok => "termine",
        EtatDeSante.Ko => "urgent",
        _ => "a-faire",
    };

    public static string Icone(EtatDeSante s) => s switch
    {
        EtatDeSante.Ok => "fa-heart-pulse",
        EtatDeSante.Ko => "fa-heart-crack",
        _ => "fa-circle-question",
    };

    /// <summary>Durée d'une exécution terminée ; null tant qu'elle n'a ni début ni fin.</summary>
    public static TimeSpan? Duree(DeploiementDto d) => d.DebutLe is { } debut && d.FinLe is { } fin ? fin - debut : null;
}
