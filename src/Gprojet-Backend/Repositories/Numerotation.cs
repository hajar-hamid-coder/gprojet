using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories;

/// <summary>Verrou de numérotation par projet (EXG, US, RG, DC) : un numéro continu sans doublon, pris dans la transaction du cas d'usage.</summary>
internal static class Numerotation
{
    public static async Task VerrouillerAsync(GpDbContext db, string prefixe, Guid projetId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Le numéro doit être obtenu dans la transaction du cas d'usage (IUnitOfWork.ExecuterDansTransactionAsync).");
        }

        var cle = prefixe + ":" + projetId;
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtext({cle}))", ct);
    }
}
