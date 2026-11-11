using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Repositories.Conception;

/// <summary>Écrans, champs et actions d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IEcranRepository
{
    /// <summary>Verrou transactionnel de la numérotation ECR du projet : à prendre AVANT <see cref="ProchainNumeroAsync"/>.</summary>
    Task VerrouillerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Verrou transactionnel des champs et actions d'un écran (réordonnancement, ajouts, suppressions concurrents sérialisés).</summary>
    Task VerrouillerEcranAsync(Guid ecranId, CancellationToken ct = default);

    /// <summary>Prochain numéro ECR du projet (supprimés compris), sous verrou.</summary>
    Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Page de l'inventaire (écrans avec champs et actions pour les compteurs), triée par numéro ; <paramref name="recherche"/> porte sur le nom.</summary>
    Task<PageResultat<Ecran>> RechercherAsync(Guid projetId, TypeEcran? type, StatutEcran? statut, string? moduleFonctionnel, string? recherche, PageRequete page, CancellationToken ct = default);

    /// <summary>Tous les écrans du projet avec leurs actions (non suivis), triés par numéro : arborescence et parcours.</summary>
    Task<IReadOnlyList<Ecran>> ListerAvecActionsAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Écran suivi avec champs (ordonnés, attribut chargé) et actions (ordonnées) ; null s'il est d'un autre projet.</summary>
    Task<Ecran?> ObtenirFicheAsync(Guid projetId, Guid ecranId, CancellationToken ct = default);

    Task<bool> ExisteAsync(Guid projetId, Guid ecranId, CancellationToken ct = default);

    /// <summary>Entité (avec ses attributs) d'un modèle du projet ; null sinon.</summary>
    Task<Entite?> ObtenirEntiteAsync(Guid projetId, Guid entiteId, CancellationToken ct = default);

    /// <summary>Attribut d'une entité d'un modèle du projet ; null sinon.</summary>
    Task<Attribut?> ObtenirAttributAsync(Guid projetId, Guid attributId, CancellationToken ct = default);

    /// <summary>Retire la cible de navigation des actions qui menaient à l'écran supprimé (SQL direct).</summary>
    Task DetacherCibleAsync(Guid ecranId, CancellationToken ct = default);

    void Ajouter(Ecran ecran);

    void AjouterChamp(ChampEcran champ);

    void AjouterAction(ActionEcran action);

    void Supprimer(Ecran ecran);

    void Supprimer(ChampEcran champ);

    void Supprimer(ActionEcran action);
}
