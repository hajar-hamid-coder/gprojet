using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Common.Reporting;

/// <summary>
/// Projet vu par le reporting, charges en heures (même règle que la synthèse H-120) : estimé = somme des tâches ; reste = reste saisi, sinon
/// estimé × (1 − avancement) ; consommé = saisies des feuilles VALIDEE et VERROUILLEE. <paramref name="TachesEnRetard"/> : tâches non terminées
/// dont la fin prévue est passée.
/// </summary>
public sealed record ProjetReporting(
    Guid Id,
    string Code,
    string Intitule,
    string TypeCode,
    StatutProjet Statut,
    Priorite Priorite,
    Meteo Meteo,
    string CheminEntite,
    decimal AvancementPct,
    DateOnly? DateFinPrevue,
    DateOnly? DateFinReelle,
    decimal EstimeH,
    decimal ConsommeH,
    decimal ResteH,
    int TachesEnRetard)
{
    /// <summary>Écart = consommé − estimé (convention de <c>CalculCharge</c>).</summary>
    public decimal EcartH => ConsommeH - EstimeH;

    /// <summary>Consommé au-delà de l'estimé (jamais sans estimation).</summary>
    public bool EstEnDepassement => EstimeH > 0m && ConsommeH > EstimeH;

    public bool EstActif => Statut is not (StatutProjet.Cloture or StatutProjet.Archive);

    /// <summary>Jours de retard sur la fin prévue (0 si non échue, terminée ou projet clos).</summary>
    public int JoursDeRetard(DateOnly jour) =>
        EstActif && DateFinReelle is null && DateFinPrevue is { } fin && fin < jour ? jour.DayNumber - fin.DayNumber : 0;

    /// <summary>Projet actif dont la fin prévue est passée ou qui a au moins une tâche en retard.</summary>
    public bool EstEnRetard(DateOnly jour) => EstActif && (JoursDeRetard(jour) > 0 || TachesEnRetard > 0);
}
