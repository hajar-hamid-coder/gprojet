using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Repositories.Projets;

/// <summary>Repository de l'agrégat Projet (le projet, ses phases et sa chaîne d'affectation). Toute lecture passe par le périmètre.</summary>
public interface IProjetRepository
{
    /// <summary>Projet visible dans <paramref name="perimetre"/>, avec ses phases par ordre croissant (lecture seule), sinon null.</summary>
    Task<Projet?> ObtenirAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>
    /// Page des projets visibles dans <paramref name="perimetre"/>, filtrés si demandé (<paramref name="entiteId"/> : chemin du
    /// projet dans le sous-arbre de l'entité), triés par code (lecture seule).
    /// </summary>
    Task<PageResultat<Projet>> RechercherAsync(Perimetre perimetre, StatutProjet? statut, Guid? typeProjetId, Priorite? priorite, Meteo? meteo, Guid? entiteId, PageRequete page, CancellationToken ct = default);

    /// <summary>
    /// Projets visibles dont l'affectation active en attente cible l'une des <paramref name="entites"/>, avec cette affectation
    /// et ses entités source et cible (lecture seule), par code.
    /// </summary>
    Task<IReadOnlyList<Projet>> ListerAAccepterAsync(Perimetre perimetre, IReadOnlyCollection<Guid> entites, CancellationToken ct = default);

    /// <summary>Projets visibles EN_AFFECTATION, détenus (porteuse, sinon créatrice) par l'une des <paramref name="entites"/>, sans affectation en attente (lecture seule), par code.</summary>
    Task<IReadOnlyList<Projet>> ListerAAffecterAsync(Perimetre perimetre, IReadOnlyCollection<Guid> entites, CancellationToken ct = default);

    /// <summary>Paramètre <c>projet.prefixe_code</c> ; « PRJ » s'il est absent ou vide.</summary>
    Task<string> ObtenirPrefixeCodeAsync(CancellationToken ct = default);

    /// <summary>Paramètre <c>alerte.delai_affectation_jours</c> ; 5 s'il est absent ou invalide.</summary>
    Task<int> ObtenirDelaiAffectationJoursAsync(CancellationToken ct = default);

    /// <summary>
    /// Lecture technique du job système, hors périmètre utilisateur (aucun utilisateur courant) : affectations actives EN_ATTENTE
    /// de projets non supprimés, déposées avant <paramref name="avant"/>, avec leur entité cible (lecture seule).
    /// </summary>
    Task<IReadOnlyList<AffectationProjet>> ListerEnAttenteAvantAsync(DateTimeOffset avant, CancellationToken ct = default);

    void Ajouter(Projet projet);

    /// <summary>
    /// Verrouille la ligne du projet (<c>FOR UPDATE</c>, jusqu'à la fin de la transaction : deux transitions d'affectation
    /// sur le même projet sont sérialisées), puis le renvoie suivi, avec toutes ses affectations, s'il est visible dans
    /// <paramref name="perimetre"/> ; sinon null. Doit être appelée dans la transaction du cas d'usage.
    /// </summary>
    Task<Projet?> VerrouillerPourAffectationAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    Task<bool> EstVisibleAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Chaîne d'affectation du projet, de la plus ancienne à la plus récente, avec les entités source et cible (lecture seule).</summary>
    Task<IReadOnlyList<AffectationProjet>> ListerAffectationsAsync(Guid projetId, CancellationToken ct = default);

    void AjouterAffectation(AffectationProjet affectation);

    /// <summary>Comme <see cref="VerrouillerPourAffectationAsync"/>, avec l'équipe du projet (membres non supprimés) au lieu des affectations.</summary>
    Task<Projet?> VerrouillerPourEquipeAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Équipe du projet (lecture seule), par rôle puis par date d'ajout.</summary>
    Task<IReadOnlyList<MembreProjet>> ListerMembresAsync(Guid projetId, CancellationToken ct = default);

    void AjouterMembre(MembreProjet membre);

    void SupprimerMembre(MembreProjet membre);

    /// <summary>
    /// Somme des quotas de l'agent (rôles membre et chef de projet) sur ses autres appartenances dont le projet n'est ni
    /// clos ni archivé et dont la période chevauche [<paramref name="debut"/>, <paramref name="fin"/>] (dates vides = ouvert).
    /// </summary>
    Task<decimal> SommeQuotasAutresMembresAsync(Guid agentId, Guid sauf, DateOnly? debut, DateOnly? fin, CancellationToken ct = default);

    /// <summary>Projet visible, suivi, avec son équipe et ses entités créatrice et porteuse (droits d'écriture du suivi), sinon null.</summary>
    Task<Projet?> ObtenirPourSuiviAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Comme <see cref="ObtenirPourSuiviAsync"/>, après verrou de ligne (<c>FOR UPDATE</c>) : sérialise les écritures qui renumérotent les phases. Dans la transaction du cas d'usage.</summary>
    Task<Projet?> VerrouillerPourSuiviAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Écrit les caches de charge (jours-homme) et d'avancement par UPDATE direct : le compteur de tickets étant incrémenté en SQL, l'entité suivie a un xmin périmé.</summary>
    Task EcrireAvancementAsync(Guid id, decimal chargeEstimeeJh, decimal avancementPct, CancellationToken ct = default);

    /// <summary>Vrai si la phase (non supprimée) appartient au projet.</summary>
    Task<bool> PhaseDuProjetAsync(Guid projetId, Guid phaseId, CancellationToken ct = default);

    /// <summary>Jalons du projet par date prévue (lecture seule).</summary>
    Task<IReadOnlyList<Jalon>> ListerJalonsAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Jalon suivi par le contexte, sinon null.</summary>
    Task<Jalon?> ObtenirJalonAsync(Guid projetId, Guid jalonId, CancellationToken ct = default);

    void AjouterJalon(Jalon jalon);

    void SupprimerJalon(Jalon jalon);

    /// <summary>Éléments RAID du projet, filtrés si demandé, du plus critique au moins critique (lecture seule).</summary>
    Task<IReadOnlyList<ElementRaid>> ListerRaidAsync(Guid projetId, TypeElementRaid? type, StatutElementRaid? statut, CancellationToken ct = default);

    /// <summary>Élément RAID suivi par le contexte, sinon null.</summary>
    Task<ElementRaid?> ObtenirRaidAsync(Guid projetId, Guid elementId, CancellationToken ct = default);

    void AjouterRaid(ElementRaid element);

    void SupprimerRaid(ElementRaid element);
}
