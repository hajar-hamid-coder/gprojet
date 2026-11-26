using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Repositories.Planification;

/// <summary>Repository de l'agrégat Ticket (le ticket et ses liens). Le périmètre du projet est contrôlé en amont.</summary>
public interface ITicketRepository
{
    /// <summary>Tickets du projet (ceux de <paramref name="tacheId"/> si fourni), par tâche puis rang (lecture seule).</summary>
    Task<IReadOnlyList<Ticket>> ListerAsync(Guid projetId, Guid? tacheId, CancellationToken ct = default);

    Task<Ticket?> ObtenirAsync(Guid projetId, Guid ticketId, CancellationToken ct = default);

    /// <summary>Tickets non terminés assignés à l'agent, dans son périmètre, par numéro (lecture seule).</summary>
    Task<IReadOnlyList<Ticket>> ListerOuvertsDeLAssigneAsync(Guid agentId, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Tickets de la tâche suivis, par rang : servent à renuméroter.</summary>
    Task<List<Ticket>> ListerSuivisDeLaTacheAsync(Guid tacheId, CancellationToken ct = default);

    /// <summary>
    /// Numéro suivant du projet, obtenu par <c>UPDATE … SET prochain_numero_ticket = prochain_numero_ticket + 1 RETURNING</c> : atomique,
    /// jamais réutilisé. Doit être appelé dans la transaction du cas d'usage.
    /// </summary>
    Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Ticket de ce numéro dans le périmètre, sans suivi (lecture seule) ; null si absent ou hors périmètre.</summary>
    Task<Ticket?> ObtenirParNumeroAsync(string numero, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Statut de code <paramref name="code"/> dans le workflow du statut <paramref name="statutId"/>, ou null.</summary>
    Task<Guid?> StatutIdParCodeAsync(Guid statutId, string code, CancellationToken ct = default);

    Task<TypeTicket?> ObtenirTypeAsync(Guid typeTicketId, CancellationToken ct = default);

    /// <summary>Type de ticket actif de ce code (ANOMALIE_RECETTE…) ; null s'il est absent ou inactif.</summary>
    Task<TypeTicket?> ObtenirTypeParCodeAsync(string code, CancellationToken ct = default);

    /// <summary>Statut initial du workflow, ou null s'il n'en a pas.</summary>
    Task<Guid?> StatutInitialIdAsync(Guid workflowId, CancellationToken ct = default);

    /// <summary>Vrai si du temps a été saisi sur le ticket.</summary>
    Task<bool> ATempsSaisiAsync(Guid ticketId, CancellationToken ct = default);

    /// <summary>Tickets de la tâche marqués bloquants et dont le statut n'est pas de catégorie TERMINE, par numéro (lecture seule).</summary>
    Task<IReadOnlyList<Ticket>> ListerBloquantsOuvertsAsync(Guid tacheId, CancellationToken ct = default);

    /// <summary>Tickets non supprimés du projet réduits à ce qu'il faut à la remontée d'avancement : une seule requête pour tout le projet.</summary>
    Task<IReadOnlyList<TicketAvancement>> ListerPourAvancementAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Liens dont le ticket est la source ou la cible (lecture seule).</summary>
    Task<IReadOnlyList<LienTicket>> ListerLiensAsync(Guid ticketId, CancellationToken ct = default);

    Task<LienTicket?> ObtenirLienAsync(Guid ticketId, Guid lienId, CancellationToken ct = default);

    Task<bool> LienExisteAsync(Guid sourceId, Guid cibleId, TypeLienTicket type, CancellationToken ct = default);

    void Ajouter(Ticket ticket);

    void Supprimer(Ticket ticket);

    void AjouterLien(LienTicket lien);

    void SupprimerLien(LienTicket lien);

    void AppliquerVersionAttendue(Ticket ticket, uint version);
}
