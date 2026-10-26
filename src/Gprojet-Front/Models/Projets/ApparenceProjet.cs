using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Front.Models.Projets;

/// <summary>Classes de badge (charte) des valeurs d'état d'un projet ; le libellé reste porté par le texte, jamais par la seule couleur.</summary>
public static class ApparenceProjet
{
    public static string Classe(StatutDeProjet s) => s switch
    {
        StatutDeProjet.Brouillon => "brouillon",
        StatutDeProjet.EnAffectation => "en-attente",
        StatutDeProjet.EnCours => "en-cours",
        StatutDeProjet.Suspendu => "suspendu",
        StatutDeProjet.Cloture => "cloture",
        _ => "archive",
    };

    public static string Classe(MeteoProjet m) => m switch
    {
        MeteoProjet.Vert => "termine",
        MeteoProjet.Orange => "en-attente",
        _ => "urgent",
    };

    public static string Classe(StatutDeJalon s) => s switch
    {
        StatutDeJalon.Atteint => "atteint",
        StatutDeJalon.EnRetard => "en-retard",
        StatutDeJalon.Annule => "annule",
        _ => "a-venir",
    };
}
