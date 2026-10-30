using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;

namespace Gprojet.Backend.Repositories.Reporting;

/// <summary>
/// Requêtes de lecture du reporting hiérarchique (projections, sans mapping). Toutes prennent le périmètre en paramètre obligatoire et le
/// filtrent en SQL (<c>ltree</c>) ; la date de référence (« aujourd'hui ») est <see cref="Perimetre.Date"/>. Charges en heures.
/// </summary>
public interface IReportingRepository
{
    /// <summary>Nombre de projets visibles par statut, type, priorité et météo.</summary>
    Task<SynthesePortefeuille> SynthesePortefeuilleAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>
    /// Sous-entités directes (actives) de <paramref name="entiteId"/> avec les indicateurs de leurs projets, plus l'entité elle-même si des
    /// projets lui sont rattachés directement ; vide si l'entité n'est pas dans le périmètre (aucune ligne d'une autre branche).
    /// </summary>
    Task<IReadOnlyList<ComparatifEntite>> ComparerSousEntitesAsync(Perimetre perimetre, Guid entiteId, CancellationToken ct = default);

    /// <summary>Charges (estimé, consommé, reste, écart) de chaque projet visible, par code.</summary>
    Task<IReadOnlyList<ProjetReporting>> ChargesEtEcartsAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Projets actifs en retard (fin prévue passée ou tâche en retard) ou en dépassement de charge, par code.</summary>
    Task<IReadOnlyList<ProjetReporting>> RetardsAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Affectations en attente de réponse d'une entité du périmètre, la plus ancienne d'abord.</summary>
    Task<IReadOnlyList<AffectationEnAttente>> AffectationsEnAttenteAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Délais de réponse aux affectations, par entité cible du périmètre (agrégats sans détail de projet).</summary>
    Task<IReadOnlyList<DelaiAffectation>> DelaisAffectationAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Validations de fin de phase en attente sur les projets visibles, la plus ancienne d'abord.</summary>
    Task<IReadOnlyList<ValidationEnAttente>> ValidationsEnAttenteAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Jalons des projets visibles prévus dans les 90 prochains jours (aujourd'hui compris), par date.</summary>
    Task<IReadOnlyList<JalonAEcheance>> JalonsAEcheanceAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Risques critiques ouverts des projets visibles, du plus critique au moins critique.</summary>
    Task<IReadOnlyList<RisqueCritique>> RisquesCritiquesAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Vulnérabilités critiques ou bloquantes non corrigées des projets visibles, les bloquantes d'abord.</summary>
    Task<IReadOnlyList<VulnerabiliteCritique>> VulnerabilitesCritiquesAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Projets en cours du périmètre sans membre actif, par code.</summary>
    Task<IReadOnlyList<EquipeAConstituer>> EquipesAConstituerAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Reste à faire des tâches non terminées de chaque agent actif du périmètre, par nom.</summary>
    Task<IReadOnlyList<ChargeAgent>> ChargeParAgentAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Feuilles soumises des agents du périmètre (hors celles de l'agent courant), la plus ancienne d'abord.</summary>
    Task<IReadOnlyList<FeuilleEnAttente>> FeuillesAValiderAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Tâches non terminées des projets visibles qui sont critiques ou ont un ticket bloquant ouvert, par code projet puis WBS.</summary>
    Task<IReadOnlyList<TacheASurveiller>> TachesBloqueesOuCritiquesAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Tâches non terminées dont l'agent courant est responsable (projets visibles), priorité décroissante puis échéance puis WBS.</summary>
    Task<IReadOnlyList<MaTache>> MesTachesAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Tickets non terminés assignés à l'agent courant (projets visibles), priorité décroissante puis rang puis échéance.</summary>
    Task<IReadOnlyList<MonTicket>> MesTicketsAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Heures saisies par l'agent courant du lundi au dimanche de la semaine de <see cref="Perimetre.Date"/>, quel que soit le statut de la feuille.</summary>
    Task<TempsSemaine> TempsDeLaSemaineAsync(Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Tickets non terminés des projets visibles dont l'échéance est passée, le plus en retard d'abord.</summary>
    Task<IReadOnlyList<TicketEnRetard>> TicketsEnRetardAsync(Perimetre perimetre, CancellationToken ct = default);
}
