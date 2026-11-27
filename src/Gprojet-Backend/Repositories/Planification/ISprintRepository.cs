using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Repositories.Planification;

/// <summary>Repository de l'agrégat Sprint (sprint, équipe, backlog, votes, rétrospective). Le périmètre du projet est contrôlé en amont.</summary>
public interface ISprintRepository
{
    /// <summary>Sprints du projet par numéro (lecture seule).</summary>
    Task<IReadOnlyList<Sprint>> ListerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Sprint suivi par le contexte, ou null s'il n'appartient pas au projet.</summary>
    Task<Sprint?> ObtenirAsync(Guid projetId, Guid sprintId, CancellationToken ct = default);

    /// <summary>Numéro suivant du projet, jamais réutilisé (suppressions logiques comprises) ; à appeler sous le verrou du projet.</summary>
    Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Capacité (somme des disponibilités) et points engagés (somme des points des tickets) de chaque sprint du projet.</summary>
    Task<IReadOnlyDictionary<Guid, (decimal CapaciteJh, decimal Points)>> TotauxAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Membres suivis du sprint.</summary>
    Task<List<SprintMembre>> ListerMembresAsync(Guid sprintId, CancellationToken ct = default);

    /// <summary>Tickets suivis du sprint avec leur statut, par numéro.</summary>
    Task<List<SprintTicket>> ListerTicketsAsync(Guid sprintId, CancellationToken ct = default);

    Task<SprintTicket?> ObtenirTicketAsync(Guid sprintId, Guid ticketId, CancellationToken ct = default);

    /// <summary>Vrai si le ticket est déjà dans un autre sprint non clôturé.</summary>
    Task<bool> TicketDansSprintOuvertAsync(Guid ticketId, Guid sprintId, CancellationToken ct = default);

    /// <summary>Vrai si un autre sprint du projet est en cours.</summary>
    Task<bool> ASprintEnCoursAsync(Guid projetId, Guid sprintId, CancellationToken ct = default);

    /// <summary>Vrai si un autre sprint de la phase a des dates qui recoupent [debut, fin].</summary>
    Task<bool> ARecoupementAsync(Guid phaseId, DateOnly debut, DateOnly fin, Guid sprintId, CancellationToken ct = default);

    /// <summary>Votes suivis du ticket de sprint.</summary>
    Task<List<VotePoker>> ListerVotesAsync(Guid sprintTicketId, CancellationToken ct = default);

    Task<List<PointRetrospective>> ListerPointsAsync(Guid sprintId, CancellationToken ct = default);

    Task<PointRetrospective?> ObtenirPointAsync(Guid sprintId, Guid pointId, CancellationToken ct = default);

    /// <summary>Changements de statut des tickets donnés, relevés dans l'historique d'audit, par ordre d'écriture.</summary>
    Task<IReadOnlyList<HistoriqueStatutTicket>> ListerChangementsStatutAsync(IReadOnlyCollection<Guid> ticketIds, CancellationToken ct = default);

    /// <summary>Catégorie de chaque statut de workflow cité.</summary>
    Task<IReadOnlyDictionary<Guid, CategorieStatut>> CategoriesAsync(IReadOnlyCollection<Guid> statutIds, CancellationToken ct = default);

    void Ajouter(Sprint sprint);

    void Supprimer(Sprint sprint);

    void Ajouter(SprintMembre membre);

    void Supprimer(SprintMembre membre);

    void Ajouter(SprintTicket ticket);

    void Supprimer(SprintTicket ticket);

    void Ajouter(VotePoker vote);

    void Supprimer(VotePoker vote);

    void Ajouter(PointRetrospective point);

    void Supprimer(PointRetrospective point);
}
