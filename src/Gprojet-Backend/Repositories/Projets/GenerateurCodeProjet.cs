using Gprojet.Backend.Common;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Projets;

/// <summary>
/// Codes PREFIXE-AAAA-NNNN de <c>projet.projet</c> (H-070) : verrou consultatif transactionnel par préfixe et année, puis
/// max(NNNN)+1 sur tous les projets, supprimés logiquement compris. Le verrou n'est relâché qu'à la fin de la transaction
/// de création : deux créations concurrentes ne lisent jamais le même maximum, et la numérotation reste sans trou.
/// </summary>
internal sealed class GenerateurCodeProjet(GpDbContext db, IHorloge horloge) : IGenerateurCode
{
    public async Task<string> ProchainCodeAsync(string prefixe, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Le code doit être généré dans la transaction de création (IUnitOfWork.ExecuterDansTransactionAsync).");
        }

        var racine = $"{prefixe}-{horloge.Aujourdhui.Year}-";
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtext({racine}))", ct);
        // SQL brut : le filtre global est_supprime ne doit pas s'appliquer ; seuls les suffixes numériques comptent.
        var dernier = await db.Database.SqlQuery<int>($"""
            SELECT COALESCE(MAX(substring(code FROM length({racine}) + 1)::int), 0) AS "Value"
            FROM projet.projet
            WHERE starts_with(code, {racine}) AND substring(code FROM length({racine}) + 1) ~ '^[0-9]+$'
            """).SingleAsync(ct);
        return $"{racine}{dernier + 1:D4}";
    }
}
