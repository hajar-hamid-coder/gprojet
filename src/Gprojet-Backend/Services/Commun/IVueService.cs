using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Services.Commun.Vues;

namespace Gprojet.Backend.Services.Commun;

/// <summary>
/// Vues enregistrées et filtres avancés. Une vue stocke sa requête, jamais ses résultats : <see cref="ExecuterAsync"/> la rejoue dans le périmètre
/// de celui qui lit, donc une vue partagée donne à chacun ce qu'il a le droit de voir.
/// </summary>
public interface IVueService
{
    /// <exception cref="ErreurRequeteException">Requête hors du langage (message et position).</exception>
    NoeudRequete Analyser(CibleVue cible, string requete);

    /// <summary>Crée la vue de l'agent (requête analysée avant tout enregistrement). Partage hors périmètre : 403 ; nom déjà pris : 409 ; requête invalide : 400.</summary>
    Task<VueEnregistree> CreerAsync(Perimetre perimetre, string nom, CibleVue cible, string requete, Guid? partageEntiteId, CancellationToken ct = default);

    /// <summary>Remplace le contenu d'une vue visible ; seul le propriétaire le peut (403).</summary>
    Task ModifierAsync(Perimetre perimetre, VueEnregistree vue, string nom, CibleVue cible, string requete, Guid? partageEntiteId, CancellationToken ct = default);

    /// <summary>Seul le propriétaire supprime (403).</summary>
    void Supprimer(Guid agentId, VueEnregistree vue);

    /// <summary>Exécute la requête dans <paramref name="perimetre"/> : au plus <c>LimitesVue.ResultatsMax</c> lignes, par référence.</summary>
    Task<IReadOnlyList<LigneVue>> ExecuterAsync(Perimetre perimetre, CibleVue cible, string requete, CancellationToken ct = default);
}
