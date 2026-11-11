using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Front.Models.Exigences;

/// <summary>Présentation de la matrice de traçabilité : badge de couverture (libellé + icône, jamais la seule couleur) et maillons d'une colonne.</summary>
public static class ApparenceTracabilite
{
    public static string Classe(StatutDeCouverture c) => c switch
    {
        StatutDeCouverture.Couverte => "termine",
        StatutDeCouverture.Incomplete => "urgent",
        _ => "annule",
    };

    public static string Icone(StatutDeCouverture c) => c switch
    {
        StatutDeCouverture.Couverte => "fa-circle-check",
        StatutDeCouverture.Incomplete => "fa-triangle-exclamation",
        _ => "fa-minus",
    };

    /// <summary>Maillons de <paramref name="ligne"/> pour <paramref name="colonne"/> ; vide pour une colonne non disponible.</summary>
    public static IReadOnlyList<ElementTraceDto> Elements(LigneTracabiliteDto ligne, ColonneTracabilite colonne) => colonne switch
    {
        ColonneTracabilite.Ecran => ligne.Ecrans,
        ColonneTracabilite.Entite => ligne.Entites,
        ColonneTracabilite.Ticket => ligne.Tickets,
        ColonneTracabilite.MergeRequest => ligne.MergeRequests,
        ColonneTracabilite.RegleGestion => ligne.ReglesGestion,
        _ => [],
    };
}
