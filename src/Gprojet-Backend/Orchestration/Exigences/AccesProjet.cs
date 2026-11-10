using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Projets;

namespace Gprojet.Backend.Orchestration.Exigences;

/// <summary>Accès commun des cas d'usage d'exigences : lecture (projet visible, 404 sinon) et écriture dans une transaction (projet visible chargé pour le suivi, 404 sinon).</summary>
public sealed class AccesProjet(IProjetRepository projets, IPerimetreCourant perimetre, IUnitOfWork unite)
{
    public async Task LireAsync(Guid projetId, CancellationToken ct)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }
    }

    /// <param name="verrou">Prend le verrou du projet (décisions concurrentes sérialisées) au lieu d'une simple lecture.</param>
    public async Task EcrireAsync(Guid projetId, Func<Projet, Perimetre, CancellationToken, Task> operation, CancellationToken ct, bool verrou = false)
    {
        var p = await perimetre.ObtenirAsync(ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = (verrou ? await projets.VerrouillerPourSuiviAsync(projetId, p, c) : await projets.ObtenirPourSuiviAsync(projetId, p, c))
                ?? throw new IntrouvableException("Projet introuvable.");
            await operation(projet, p, c);
            await unite.CommitAsync(c);
        }, ct);
    }
}
