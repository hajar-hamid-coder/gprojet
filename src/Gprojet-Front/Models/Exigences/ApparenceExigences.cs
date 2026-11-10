using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Front.Models.Exigences;

/// <summary>Présentation des statuts d'exigence, de demande de changement et de user story : classe de badge de la charte et icône. L'état reste porté par le libellé, jamais par la seule couleur.</summary>
public static class ApparenceExigences
{
    public static string Classe(StatutDeExigence s) => s switch
    {
        StatutDeExigence.Brouillon => "a-faire",
        StatutDeExigence.AValider => "en-attente",
        StatutDeExigence.Validee => "termine",
        StatutDeExigence.Rejetee => "urgent",
        _ => "annule",
    };

    public static string Icone(StatutDeExigence s) => s switch
    {
        StatutDeExigence.Brouillon => "fa-pen",
        StatutDeExigence.AValider => "fa-hourglass-half",
        StatutDeExigence.Validee => "fa-circle-check",
        StatutDeExigence.Rejetee => "fa-circle-xmark",
        _ => "fa-box-archive",
    };

    /// <summary>Statuts proposés depuis <paramref name="s"/> (indication : le serveur reste l'autorité des transitions et des droits).</summary>
    public static IReadOnlyList<StatutDeExigence> Suivants(StatutDeExigence s) => s switch
    {
        StatutDeExigence.Brouillon => [StatutDeExigence.AValider, StatutDeExigence.Obsolete],
        StatutDeExigence.AValider => [StatutDeExigence.Validee, StatutDeExigence.Rejetee, StatutDeExigence.Brouillon],
        StatutDeExigence.Validee => [StatutDeExigence.Obsolete],
        StatutDeExigence.Rejetee => [StatutDeExigence.Brouillon, StatutDeExigence.Obsolete],
        _ => [],
    };

    public static string Classe(StatutDeDemandeChangement s) => s switch
    {
        StatutDeDemandeChangement.Soumise => "a-faire",
        StatutDeDemandeChangement.EnAnalyse => "en-cours",
        StatutDeDemandeChangement.Acceptee => "termine",
        StatutDeDemandeChangement.Realisee => "termine",
        _ => "urgent",
    };

    public static string Icone(StatutDeDemandeChangement s) => s switch
    {
        StatutDeDemandeChangement.Soumise => "fa-paper-plane",
        StatutDeDemandeChangement.EnAnalyse => "fa-magnifying-glass",
        StatutDeDemandeChangement.Acceptee => "fa-circle-check",
        StatutDeDemandeChangement.Realisee => "fa-flag-checkered",
        _ => "fa-circle-xmark",
    };

    public static string Classe(StatutDeUserStory s) => s switch
    {
        StatutDeUserStory.Brouillon => "a-faire",
        StatutDeUserStory.Prete => "en-attente",
        StatutDeUserStory.Realisee => "termine",
        _ => "annule",
    };

    public static string Icone(StatutDeUserStory s) => s switch
    {
        StatutDeUserStory.Brouillon => "fa-pen",
        StatutDeUserStory.Prete => "fa-thumbs-up",
        StatutDeUserStory.Realisee => "fa-circle-check",
        _ => "fa-ban",
    };
}
