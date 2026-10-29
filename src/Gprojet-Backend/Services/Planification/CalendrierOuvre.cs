namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Correspondance index ↔ date des jours ouvrés de l'organisation (semaine ouvrée ISO, jours fériés), composant pur. L'index 0 est le
/// premier jour ouvré à partir de l'origine (début du projet) ; les index négatifs remontent avant l'origine. Jours générés à la demande.
/// </summary>
internal sealed class CalendrierOuvre
{
    private readonly DateOnly _origine;
    private readonly HashSet<int> _semaine;
    private readonly IReadOnlySet<DateOnly> _feries;
    private readonly List<DateOnly> _apres = []; // _apres[k] = jour d'index k
    private readonly List<DateOnly> _avant = []; // _avant[k] = jour d'index -(k + 1)

    public CalendrierOuvre(DateOnly origine, IEnumerable<int> semaineOuvree, IReadOnlySet<DateOnly> feries)
    {
        _origine = origine;
        _semaine = [.. semaineOuvree.Where(j => j is >= 1 and <= 7)];
        _feries = feries;
        if (_semaine.Count == 0)
        {
            throw new ArgumentException("La semaine ouvrée doit compter au moins un jour.", nameof(semaineOuvree));
        }
    }

    public bool EstOuvre(DateOnly jour) => _semaine.Contains(jour.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)jour.DayOfWeek) && !_feries.Contains(jour);

    public DateOnly Jour(int index)
    {
        if (index >= 0)
        {
            while (_apres.Count <= index)
            {
                _apres.Add(Suivant(_apres.Count == 0 ? _origine : _apres[^1].AddDays(1), 1));
            }

            return _apres[index];
        }

        while (_avant.Count < -index)
        {
            _avant.Add(Suivant((_avant.Count == 0 ? _origine : _avant[^1]).AddDays(-1), -1));
        }

        return _avant[-index - 1];
    }

    /// <summary>Nombre de jours ouvrés dans [origine, date) ; négatif (moins le nombre dans [date, origine)) avant l'origine.</summary>
    public int Index(DateOnly date)
    {
        if (date >= _origine)
        {
            while (_apres.Count == 0 || _apres[^1] < date)
            {
                Jour(_apres.Count);
            }

            var trouve = _apres.BinarySearch(date);
            return trouve >= 0 ? trouve : ~trouve;
        }

        var n = 0;
        while (Jour(-(n + 1)) >= date)
        {
            n++;
        }

        return -n;
    }

    private DateOnly Suivant(DateOnly jour, int sens)
    {
        while (!EstOuvre(jour))
        {
            jour = jour.AddDays(sens);
        }

        return jour;
    }
}
