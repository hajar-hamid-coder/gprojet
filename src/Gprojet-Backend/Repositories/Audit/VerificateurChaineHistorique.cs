using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories.Audit;

/// <summary>
/// Relit <c>commun.historique</c> en flux dans l'ordre des id, recalcule chaque empreinte et signale la première rupture.
/// Une ligne supprimée au milieu est détectée sur la ligne suivante (empreinte précédente différente) ; la suppression de la
/// toute dernière ligne n'est pas détectable par la seule chaîne (shortcut : ancrer la dernière empreinte hors base si requis).
/// </summary>
public sealed class VerificateurChaineHistorique(GpDbContext db)
{
    public async Task<Historique?> PremiereLigneInvalideAsync(CancellationToken ct = default)
    {
        var rupture = (await VerifierAsync(ct)).Rupture;
        return rupture is null ? null : await db.Set<Historique>().AsNoTracking().SingleAsync(h => h.Id == rupture.LigneId, ct);
    }

    public async Task<ResultatVerificationChaine> VerifierAsync(CancellationToken ct = default)
    {
        string? precedente = null;
        long position = 0;
        await foreach (var h in db.Set<Historique>().AsNoTracking().OrderBy(x => x.Id).AsAsyncEnumerable().WithCancellation(ct))
        {
            position++;
            if (h.EmpreintePrecedente != precedente)
            {
                // Maillon manquant : la ligne ne se rattache plus à celle qui la précède.
                return new(position, new RuptureChaine(h.Id, position, precedente, h.EmpreintePrecedente ?? string.Empty));
            }

            var attendue = EmpreinteHistorique.Calculer(precedente, h);
            if (h.Empreinte != attendue)
            {
                return new(position, new RuptureChaine(h.Id, position, attendue, h.Empreinte));
            }

            precedente = h.Empreinte;
        }

        return new(position, null);
    }
}
