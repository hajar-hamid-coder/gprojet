using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Conception;

/// <summary>
/// Conception des écrans (P14-T05), à appeler dans la transaction du cas d'usage. Écriture : droit d'écriture sur le projet (403 observateur, 422 projet clos).
/// Écran numéroté ECR-nnn sous verrou ; champs à ordre dense (1..n) modifié sous verrou d'écran ; champ lié uniquement à un attribut du modèle du même projet (422) ;
/// héritage des contraintes de l'attribut (<see cref="ContraintesChamp"/>). Toutes les méthodes retournent l'écran avec ses champs et actions à jour.
/// </summary>
public interface IEcranService
{
    Task<Ecran> CreerAsync(Projet projet, Ecran saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task<Ecran> ModifierAsync(Projet projet, Guid ecranId, Ecran saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerAsync(Projet projet, Guid ecranId, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task<Ecran> AjouterChampAsync(Projet projet, Guid ecranId, SaisieChamp saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task<Ecran> ModifierChampAsync(Projet projet, Guid ecranId, Guid champId, SaisieChamp saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task<Ecran> SupprimerChampAsync(Projet projet, Guid ecranId, Guid champId, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Applique l'ordre demandé (tous les champs, une fois chacun, sinon 422) : ordre dense sans trou.</summary>
    Task<Ecran> ReordonnerChampsAsync(Projet projet, Guid ecranId, IReadOnlyList<Guid> champIds, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Un champ par attribut de l'entité (ordre du modèle, contraintes héritées) ; les attributs déjà liés sont ignorés (idempotent).</summary>
    Task<Ecran> CreerChampsDepuisEntiteAsync(Projet projet, Guid ecranId, Guid entiteId, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task<Ecran> AjouterActionAsync(Projet projet, Guid ecranId, ActionEcran saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task<Ecran> ModifierActionAsync(Projet projet, Guid ecranId, Guid actionId, ActionEcran saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task<Ecran> SupprimerActionAsync(Projet projet, Guid ecranId, Guid actionId, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
