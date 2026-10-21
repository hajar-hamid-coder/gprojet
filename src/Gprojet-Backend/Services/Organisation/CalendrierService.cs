using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories.Organisation;

namespace Gprojet.Backend.Services.Organisation;

public sealed class CalendrierService(ICalendrierRepository calendrier, IAbsenceRepository absences) : ICalendrierService
{
    public async Task<decimal> JoursOuvresAsync(Guid agentId, DateOnly debut, DateOnly fin, CancellationToken ct = default)
    {
        if (fin < debut)
        {
            throw new RequeteInvalideException("La date de fin précède la date de début.");
        }

        // Une requête par type de donnée, jamais par jour.
        var semaine = await calendrier.ObtenirJoursSemaineOuvresAsync(ct);
        var feries = (await calendrier.ListerAsync(debut, fin, ct)).Select(j => j.DateFerie).ToHashSet();
        return Calculer(debut, fin, semaine, feries, await absences.ListerAsync(agentId, debut, fin, ct));
    }

    public async Task<JourFerie> DefinirJourFerieAsync(DateOnly jourFerie, string libelle, CancellationToken ct = default)
    {
        if (await calendrier.DateExisteAsync(jourFerie, ct))
        {
            throw new ConflitException("Cette date est déjà un jour férié.");
        }

        var jour = new JourFerie { DateFerie = jourFerie, Libelle = libelle };
        calendrier.Ajouter(jour);
        return jour;
    }

    /// <summary>Algorithme pur : un jour compte 1 s'il est ouvré et non férié, 0,5 s'il porte une demi-journée d'absence, 0 s'il porte une autre absence.</summary>
    public static decimal Calculer(DateOnly debut, DateOnly fin, IReadOnlyCollection<int> semaineOuvree, IReadOnlySet<DateOnly> feries, IEnumerable<Absence> absences)
    {
        var liste = absences.ToList();
        decimal total = 0;
        for (var jour = debut; jour <= fin; jour = jour.AddDays(1))
        {
            var iso = jour.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)jour.DayOfWeek;
            if (!semaineOuvree.Contains(iso) || feries.Contains(jour))
            {
                continue;
            }

            var du = liste.Where(a => a.DateDebut <= jour && a.DateFin >= jour).ToList();
            total += du.Count == 0 ? 1m : du.Any(a => !a.DemiJournee) ? 0m : 0.5m;
        }

        return total;
    }
}
