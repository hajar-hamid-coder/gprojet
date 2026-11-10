using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Cadrage;

namespace Gprojet.Backend.Services.Cadrage;

/// <summary>
/// Calculs de priorisation, purs. Scores arrondis à 2 décimales, milieu arrondi à l'écart de zéro (<see cref="MidpointRounding.AwayFromZero"/>) :
/// 1,005 donne 1,01. Un critère invalide (reach &lt; 0, impact hors échelle, confiance hors [0 ; 1], effort ≤ 0, valeur &lt; 0) lève
/// <see cref="RequeteInvalideException"/> (400) : aucune division par zéro.
/// </summary>
public static class Priorisation
{
    private const int Decimales = 2;

    private static readonly decimal[] ImpactsAutorises = [0.25m, 0.5m, 1m, 2m, 3m];

    /// <summary>RICE = (Reach × Impact × Confiance) ÷ Effort.</summary>
    public static decimal Rice(int reach, decimal impact, decimal confiance, decimal effort)
    {
        if (reach < 0)
        {
            throw new RequeteInvalideException("Reach doit être positif ou nul.");
        }

        if (!ImpactsAutorises.Contains(impact))
        {
            throw new RequeteInvalideException("L'impact doit valoir 0,25, 0,5, 1, 2 ou 3.");
        }

        if (confiance is < 0m or > 1m)
        {
            throw new RequeteInvalideException("La confiance doit être comprise entre 0 et 1.");
        }

        ExigerEffort(effort);
        return Arrondir(reach * impact * confiance / effort);
    }

    /// <summary>Valeur ÷ effort.</summary>
    public static decimal ValeurEffort(decimal valeur, decimal effort)
    {
        if (valeur < 0)
        {
            throw new RequeteInvalideException("La valeur doit être positive ou nulle.");
        }

        ExigerEffort(effort);
        return Arrondir(valeur / effort);
    }

    /// <summary>Score de l'idée selon la méthode, ou nul si l'un de ses critères manque.</summary>
    public static decimal? Score(Idee idee, MethodeClassement methode) => methode switch
    {
        MethodeClassement.Rice => idee is { Reach: { } r, Impact: { } i, Confiance: { } c, Effort: { } e } ? Rice(r, i, c, e) : null,
        MethodeClassement.ValeurEffort => idee is { Valeur: { } v, Effort: { } e } ? ValeurEffort(v, e) : null,
        _ => throw new RequeteInvalideException("Méthode de classement inconnue."),
    };

    /// <summary>Score décroissant, ex æquo par numéro IDE croissant ; les idées non évaluées suivent, par numéro, sans rang.</summary>
    public static IReadOnlyList<IdeeClassee> Classer(IEnumerable<Idee> idees, MethodeClassement methode)
    {
        var notees = idees.Select(i => (Idee: i, Score: Score(i, methode))).ToList();
        var avecScore = notees.Where(x => x.Score is not null).OrderByDescending(x => x.Score).ThenBy(x => x.Idee.Numero).ToList();
        return
        [
            .. avecScore.Select((x, k) => new IdeeClassee(x.Idee, k + 1, x.Score)),
            .. notees.Where(x => x.Score is null).OrderBy(x => x.Idee.Numero).Select(x => new IdeeClassee(x.Idee, null, null)),
        ];
    }

    private static void ExigerEffort(decimal effort)
    {
        if (effort <= 0)
        {
            throw new RequeteInvalideException("L'effort doit être strictement positif.");
        }
    }

    private static decimal Arrondir(decimal valeur) => Math.Round(valeur, Decimales, MidpointRounding.AwayFromZero);
}
