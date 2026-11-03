using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Orchestration.Modelisation;

/// <summary>
/// Socle des cas d'usage du métamodèle. Lecture : projet hors périmètre, modèle ou ressource absents = 404. Écriture : une transaction
/// qui verrouille le projet (périmètre, puis 404 s'il est hors périmètre), charge le modèle, exécute l'opération et valide ;
/// le droit d'écriture est contrôlé par les services (403 / 422).
/// </summary>
public abstract class OrchestrateurModelisation(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite)
{
    protected IModeleRepository Modeles { get; } = modeles;

    protected IUnitOfWork Unite { get; } = unite;

    protected async Task ExigerProjetVisibleAsync(Guid projetId, CancellationToken ct)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }
    }

    protected Guid ActeurId => utilisateur.Id;

    protected DateOnly Aujourdhui => horloge.Aujourdhui;

    /// <summary>Projet avec son équipe, lu dans le périmètre (404 sinon).</summary>
    protected async Task<Projet> LireProjetPourSuiviAsync(Guid projetId, CancellationToken ct) =>
        await projets.ObtenirPourSuiviAsync(projetId, await perimetre.ObtenirAsync(ct), ct) ?? throw new IntrouvableException("Projet introuvable.");

    protected async Task<ModeleDomaine> LireModeleAsync(Guid projetId, Guid modeleId, CancellationToken ct)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        return await Modeles.ObtenirModeleAsync(projetId, modeleId, ct) ?? throw new IntrouvableException("Modèle introuvable.");
    }

    protected async Task EcrireAsync(Guid projetId, Guid? modeleId, Func<ContexteEcriture, CancellationToken, Task> operation, CancellationToken ct)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        await Unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.VerrouillerPourSuiviAsync(projetId, visibles, c) ?? throw new IntrouvableException("Projet introuvable.");
            ModeleDomaine? modele = null;
            if (modeleId is { } id)
            {
                modele = await Modeles.ObtenirModeleAsync(projetId, id, c) ?? throw new IntrouvableException("Modèle introuvable.");
            }

            await operation(new ContexteEcriture(projet, modele, utilisateur.Id, horloge.Aujourdhui), c);
            await Unite.CommitAsync(c);
        }, ct);
    }

    /// <summary>Comme <see cref="EcrireAsync"/> et rend la ressource écrite (à projeter après la validation, qui rafraîchit son jeton de concurrence).</summary>
    protected async Task<T> EcrireRetourAsync<T>(Guid projetId, Guid? modeleId, Func<ContexteEcriture, CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        T? resultat = default;
        await EcrireAsync(projetId, modeleId, async (c, t) => resultat = await operation(c, t), ct);
        return resultat!;
    }

    protected static T Trouve<T>(T? ressource, string libelle) where T : class =>
        ressource ?? throw new IntrouvableException($"{libelle} introuvable.");
}
