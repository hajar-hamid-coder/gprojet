using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Qualite;

namespace Gprojet.Backend.Services.Qualite;

/// <summary>
/// Cahier de recette : plans, cas (générés depuis les critères d'acceptation ou saisis), campagnes par version et environnement, exécutions pas à pas,
/// anomalies de recette. À appeler dans la transaction du cas d'usage (numérotation PT / CT / CAM sous verrou). Écriture : droit d'écriture du projet
/// (403, 422 si clos). Plan archivé, campagne terminée ou validée : 409.
/// </summary>
public interface IRecetteService
{
    Task<PlanTest> CreerPlanAsync(Projet projet, PlanTest saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task ModifierPlanAsync(Projet projet, PlanTest plan, PlanTest saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Brouillon vers Valide (au moins un cas actif) ou Archive, Valide vers Archive ; 409 sinon.</summary>
    Task ChangerStatutPlanAsync(Projet projet, PlanTest plan, StatutPlanTest statut, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Un cas par critère d'acceptation du projet pas encore couvert dans le plan (idempotent) ; renvoie (créés, déjà présents).</summary>
    Task<(int Crees, int DejaPresents)> GenererCahierAsync(Projet projet, PlanTest plan, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task<CasTest> AjouterCasAsync(Projet projet, PlanTest plan, CasTest saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task ModifierCasAsync(Projet projet, CasTest cas, CasTest saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Campagne Planifiee ; une exécution « non exécutée » par cas actif du plan (plan archivé ou sans cas : 409 ; environnement d'un autre projet : 400).</summary>
    Task<CampagneTest> CreerCampagneAsync(Projet projet, PlanTest plan, CampagneTest saisie, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default);

    Task DemarrerCampagneAsync(Projet projet, CampagneTest campagne, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default);

    Task TerminerCampagneAsync(Projet projet, CampagneTest campagne, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>Enregistre le résultat d'une exécution « non exécutée » (la campagne démarre seule si besoin) ; étape en échec hors du cas : 400.</summary>
    Task ExecuterAsync(Projet projet, CampagneTest campagne, ExecutionTest execution, ExecutionTest resultat, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>Nouveau passage « non exécuté » du même cas après un résultat (une seule exécution en attente par cas, 409 sinon).</summary>
    Task<ExecutionTest> RetesterAsync(Projet projet, CampagneTest campagne, ExecutionTest execution, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>
    /// Ticket ANOMALIE_RECETTE dans <paramref name="tache"/>, rattaché à l'exécution en échec (409 si autre statut ou déjà ouvert) et lié à l'exigence
    /// (version courante) du cas dans la matrice de traçabilité.
    /// </summary>
    Task<Ticket> CreerAnomalieAsync(Projet projet, CampagneTest campagne, ExecutionTest execution, Tache tache, string? titre, string? description, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>
    /// Importe un rapport JUnit : chaque test rapproché (par <c>classname.name</c>) d'un cas automatisé actif du plan donne une exécution automatique (l'exécution en attente du cas,
    /// sinon un re-test). Tests sans cas : renvoyés en second. XML invalide : 400 ; campagne terminée : 409 ; la campagne démarre seule si besoin.
    /// </summary>
    Task<(int Importes, IReadOnlyList<string> NonRapproches)> ImporterJunitAsync(Projet projet, CampagneTest campagne, string rapport, string? pipelineId, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>Remplace les réserves du PV (campagne validée : 409).</summary>
    Task ModifierReservesAsync(Projet projet, CampagneTest campagne, string? reserves, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>
    /// Validation métier (signature) du PV : par le chef de projet ou un chef habilité à affecter dans l'entité détentrice (403 sinon) ; campagne non terminée ou déjà
    /// validée : 409. Enregistre validateur, date et réserves éventuelles ; le changement est tracé par l'historique d'audit. Le PV validé est immuable.
    /// </summary>
    Task ValiderPvAsync(Projet projet, CampagneTest campagne, string? reserves, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default);

    Task<ResultatCouverture> CalculerCouvertureAsync(Guid projetId, CancellationToken ct = default);
}
