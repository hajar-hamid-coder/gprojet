using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Règles d'automatisation d'un projet (P16-T04) et leur application à un ticket. Jeu fermé : déclencheurs, conditions et actions sont des
/// énumérations et des identifiants contrôlés, jamais une expression évaluée. Une règle n'agit que sur un ticket de son projet, n'assigne qu'un
/// membre de l'équipe, ne passe qu'à un statut du workflow du ticket et ne notifie que le chef de projet, l'assigné ou le rapporteur du ticket.
/// Gestion : chef de projet ou chef (et délégataires du droit d'affecter) de l'entité détentrice (403) ; projet clos ou archivé : 422.
/// Aucun enregistrement ici.
/// </summary>
public interface IAutomatisationService
{
    /// <summary>Contrôle la saisie (statut et type des conditions, assigné et statut des actions : 400) puis ajoute la règle au projet.</summary>
    Task CreerAsync(Projet projet, RegleAutomatisation saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Remplace nom, activation, déclencheur, conditions et actions de <paramref name="existante"/>.</summary>
    Task ModifierAsync(Projet projet, RegleAutomatisation existante, RegleAutomatisation saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerAsync(Projet projet, RegleAutomatisation regle, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>
    /// Conditions de la règle (ET) sur l'état du ticket : statut, priorité, type, bloquant (marqué et non terminé) et, pour TICKET_INACTIF,
    /// plus de <c>si_jours_inactif</c> jours dans son statut (<paramref name="joursDansStatut"/>).
    /// </summary>
    bool EstSatisfaite(RegleAutomatisation regle, Ticket ticket, CategorieStatut categorie, int? joursDansStatut);

    /// <summary>
    /// Applique les actions dans l'ordre, toutes contrôlées avant la première modification (refus : RegleMetierException, ticket inchangé) ;
    /// renvoie les effets à publier.
    /// </summary>
    Task<EffetsAutomatisation> AppliquerAsync(Projet projet, RegleAutomatisation regle, Ticket ticket, DateOnly jour, CancellationToken ct = default);
}
