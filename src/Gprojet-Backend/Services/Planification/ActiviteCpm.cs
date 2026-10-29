namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Activité du réseau CPM. Unité : le jour ouvré du calendrier de l'organisation, repéré par son index (0 = premier jour ouvré du
/// projet, voir <see cref="CalendrierOuvre"/>) ; une fin est exclusive (une tâche [3, 5) occupe les jours 3 et 4).
/// <see cref="Travail"/> = jours de travail à fournir (charge / heures par jour, 0 = jalon) ; <see cref="Capacite"/> = part d'un jour
/// ouvré que le responsable y consacre ; <see cref="Capacites"/> = exceptions par jour (absences : 0 ou demi-journée) ;
/// <see cref="DebutImpose"/> / <see cref="FinImposee"/> = dates réelles, qui ne bougent plus.
/// </summary>
internal sealed record ActiviteCpm(
    Guid Id,
    decimal Travail,
    decimal Capacite = 1m,
    IReadOnlyDictionary<int, decimal>? Capacites = null,
    int? DebutImpose = null,
    int? FinImposee = null)
{
    public decimal Capacite { get; } = Capacite > 0 ? Capacite : throw new ArgumentOutOfRangeException(nameof(Capacite), "La capacité doit être positive.");

    private decimal CapaciteDu(int jour) => Capacites is not null && Capacites.TryGetValue(jour, out var c) ? c : Capacite;

    private bool EstFigee => DebutImpose is not null && FinImposee is not null;

    /// <summary>Premier jour productif à partir de <paramref name="jour"/> (un jalon ne se décale pas).</summary>
    public int PremierJour(int jour)
    {
        while (Travail > 0 && !EstFigee && CapaciteDu(jour) <= 0)
        {
            jour++;
        }

        return jour;
    }

    /// <summary>Fin (exclusive) du travail commencé le jour <paramref name="debut"/>.</summary>
    public int Fin(int debut)
    {
        if (EstFigee)
        {
            return debut + (FinImposee!.Value - DebutImpose!.Value);
        }

        var jour = debut;
        for (decimal fait = 0; fait < Travail; jour++)
        {
            fait += CapaciteDu(jour);
        }

        return jour;
    }

    /// <summary>Début du travail qui se termine (fin exclusive) le jour <paramref name="fin"/>.</summary>
    public int Debut(int fin)
    {
        if (EstFigee)
        {
            return fin - (FinImposee!.Value - DebutImpose!.Value);
        }

        var jour = fin;
        for (decimal fait = 0; fait < Travail;)
        {
            fait += CapaciteDu(--jour);
        }

        return jour;
    }
}
