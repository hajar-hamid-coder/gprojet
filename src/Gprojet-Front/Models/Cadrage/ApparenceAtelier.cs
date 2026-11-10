using Gprojet.Backend.Contracts.Cadrage;

namespace Gprojet.Front.Models.Cadrage;

/// <summary>Classes de badge (charte) des statuts d'atelier et d'idée ; le libellé reste porté par le texte, jamais par la seule couleur.</summary>
public static class ApparenceAtelier
{
    public static string Classe(StatutDeSession s) => s switch
    {
        StatutDeSession.Planifiee => "en-attente",
        StatutDeSession.EnCours => "en-cours",
        _ => "termine",
    };

    public static string Classe(StatutDeIdee s) => s switch
    {
        StatutDeIdee.Proposee => "brouillon",
        StatutDeIdee.Retenue => "en-cours",
        StatutDeIdee.Ecartee => "archive",
        _ => "termine",
    };
}
