using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Services.Temps;

/// <summary>
/// Reprévision de la date de fin du projet par la vélocité réelle (H-120). Toutes les grandeurs sont en jours-homme (j-h), sur les tâches.
/// <code>
/// écoulés  = jours ouvrés dans [début, aujourd'hui)             (début réel, sinon prévu ; calendrier et fériés de l'organisation)
/// réalisé  = estimé − reste à faire
/// vélocité = réalisé / écoulés                                  (j-h d'avancement par jour ouvré)
/// restants = ⌈ reste à faire / vélocité ⌉ = ⌈ reste × écoulés / réalisé ⌉   (jours ouvrés)
/// fin      = restants-ième jour ouvré à partir d'aujourd'hui, aujourd'hui compris s'il est ouvré
/// </code>
/// Pas de reprévision (null, jamais d'exception) sans début, tant que le projet n'a pas commencé (écoulés ≤ 0), sans avancement
/// réalisé (vélocité nulle), sans reste à faire, ou au-delà de <see cref="JoursRestantsMax"/> jours ouvrés.
/// </summary>
internal static class Reprevision
{
    /// <summary>Au-delà (vélocité quasi nulle), la date n'a plus de sens : pas de reprévision.</summary>
    public const int JoursRestantsMax = 2000;

    /// <summary>Jours ouvrés restants ⌈reste × écoulés / réalisé⌉, ou null si la vélocité ne permet pas de les calculer.</summary>
    public static int? JoursOuvresRestants(decimal estimeJ, decimal resteJ, int ecoules)
    {
        var realise = estimeJ - resteJ;
        if (ecoules <= 0 || realise <= 0m || resteJ <= 0m)
        {
            return null;
        }

        var restants = Math.Ceiling(resteJ * ecoules / realise);
        return restants is >= 1m and <= JoursRestantsMax ? (int)restants : null;
    }

    /// <summary><paramref name="calendrier"/> a pour origine le début du projet (index 0 = premier jour ouvré à partir du début).</summary>
    public static DateOnly? FinReprevue(DateOnly? debut, DateOnly aujourdhui, decimal estimeJ, decimal resteJ, CalendrierOuvre calendrier)
    {
        if (debut is null || debut >= aujourdhui)
        {
            return null;
        }

        var ecoules = calendrier.Index(aujourdhui);
        return JoursOuvresRestants(estimeJ, resteJ, ecoules) is { } restants ? calendrier.Jour(ecoules + restants - 1) : null;
    }
}
