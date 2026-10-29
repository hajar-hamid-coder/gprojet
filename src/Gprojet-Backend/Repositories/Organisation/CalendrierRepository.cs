using System.Globalization;
using System.Text.Json;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Organisation;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Organisation;

internal sealed class CalendrierRepository(GpDbContext db) : RepositoryBase<JourFerie>(db), ICalendrierRepository
{
    private static readonly int[] LundiVendredi = [1, 2, 3, 4, 5];

    public async Task<IReadOnlyList<JourFerie>> ListerAsync(DateOnly debut, DateOnly fin, CancellationToken ct = default) =>
        await Db.Set<JourFerie>().AsNoTracking().Where(j => j.DateFerie >= debut && j.DateFerie <= fin).OrderBy(j => j.DateFerie).ToListAsync(ct);

    public Task<bool> DateExisteAsync(DateOnly jourFerie, CancellationToken ct = default) =>
        Db.Set<JourFerie>().AnyAsync(j => j.DateFerie == jourFerie, ct);

    public async Task<decimal> ObtenirHeuresParJourAsync(CancellationToken ct = default)
    {
        var valeur = await Db.Set<Parametre>().AsNoTracking().Where(p => p.Cle == "temps.heures_par_jour").Select(p => p.Valeur).FirstOrDefaultAsync(ct);
        return decimal.TryParse(valeur, NumberStyles.Number, CultureInfo.InvariantCulture, out var heures) && heures > 0 ? heures : 8m;
    }

    public async Task<IReadOnlyList<int>> ObtenirJoursSemaineOuvresAsync(CancellationToken ct = default)
    {
        var valeur = await Db.Set<Parametre>().AsNoTracking().Where(p => p.Cle == "temps.jours_ouvres").Select(p => p.Valeur).FirstOrDefaultAsync(ct);
        try
        {
            var jours = valeur is null ? null : JsonSerializer.Deserialize<int[]>(valeur);
            return jours is { Length: > 0 } && jours.All(j => j is >= 1 and <= 7) ? jours : LundiVendredi;
        }
        catch (JsonException)
        {
            return LundiVendredi;
        }
    }
}
