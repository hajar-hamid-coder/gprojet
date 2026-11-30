using System.Linq.Expressions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Repositories.Commun;

/// <summary>
/// Vues enregistrées (table commun.vue_enregistree) et exécution de leurs filtres. Les trois <c>Lister…Async</c> sont des lectures en projection,
/// toujours bornées par le périmètre passé : le prédicat de la vue ne peut qu'ajouter des conditions, jamais en retirer.
/// </summary>
public interface IVueRepository
{
    void Ajouter(VueEnregistree vue);

    void Supprimer(VueEnregistree vue);

    /// <summary>Vue de l'agent ou partagée avec lui (son entité est celle du partage ou en descend), suivie ; null sinon (inconnue ou invisible).</summary>
    Task<VueEnregistree?> ObtenirVisibleAsync(Guid agentId, Guid vueId, CancellationToken ct = default);

    /// <summary>Vues visibles de l'agent (les siennes puis les partagées avec lui), de cette cible si fournie, par nom (lecture seule).</summary>
    Task<IReadOnlyList<VueEnregistree>> ListerVisiblesAsync(Guid agentId, CibleVue? cible, CancellationToken ct = default);

    /// <summary>Vrai si l'agent a déjà une vue de ce nom pour cette cible (hors <paramref name="sauf"/>).</summary>
    Task<bool> NomUtiliseAsync(Guid agentId, CibleVue cible, string nom, Guid? sauf, CancellationToken ct = default);

    /// <summary>Vrai si l'entité fait partie du périmètre : on ne partage qu'avec ce qu'on voit.</summary>
    Task<bool> EntiteVisibleAsync(Perimetre perimetre, Guid entiteId, CancellationToken ct = default);

    Task<IReadOnlyList<LigneVue>> ListerProjetsAsync(Perimetre perimetre, Expression<Func<Projet, bool>> filtre, int limite, CancellationToken ct = default);

    Task<IReadOnlyList<LigneVue>> ListerTachesAsync(Perimetre perimetre, Expression<Func<Tache, bool>> filtre, int limite, CancellationToken ct = default);

    Task<IReadOnlyList<LigneVue>> ListerTicketsAsync(Perimetre perimetre, Expression<Func<Ticket, bool>> filtre, int limite, CancellationToken ct = default);
}
