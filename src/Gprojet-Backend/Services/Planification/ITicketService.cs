using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Tickets d'une tâche (H-101). Le projet doit avoir été chargé avec son équipe ; aucun enregistrement ici. Écriture : mêmes droits que
/// les tâches (403, 422 si projet clos). Un ticket est « bloquant » s'il est marqué <c>est_bloquant</c> et que son statut n'est pas de
/// catégorie TERMINE : il empêche la clôture de sa tâche.
/// </summary>
public interface ITicketService
{
    /// <summary>
    /// Crée le ticket dans <paramref name="tache"/> à la position <paramref name="rang"/> (fin de liste si absent), au statut initial du workflow de son type
    /// (type inconnu ou inactif : 400), avec le numéro atomique du projet ; l'assigné doit être un membre actif de l'équipe (400).
    /// </summary>
    Task CreerAsync(Projet projet, Tache tache, Ticket saisie, int? rang, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Applique les champs saisis (hors tâche, type, numéro, statut, rang) à <paramref name="existant"/>.</summary>
    Task ModifierAsync(Projet projet, Ticket existant, Ticket saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Place le ticket à la position <paramref name="rang"/> de sa tâche ; les rangs restent 1..n.</summary>
    Task DeplacerAsync(Projet projet, Ticket ticket, int rang, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Transition du workflow du ticket permise à l'acteur (422 sinon).</summary>
    Task TransiterAsync(Projet projet, Ticket ticket, Guid statutVersId, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Suppression logique, refusée (409) si du temps a été saisi sur le ticket ; les rangs restants sont renumérotés.</summary>
    Task SupprimerAsync(Projet projet, Ticket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Lien <paramref name="source"/> → <paramref name="cible"/> : auto-lien 400, ticket d'un autre projet 400, doublon 409.</summary>
    Task AjouterLienAsync(Projet projet, Ticket source, Ticket cible, TypeLienTicket type, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerLienAsync(Projet projet, LienTicket lien, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
