using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Création (<see cref="TacheId"/> et <see cref="TypeTicketId"/> obligatoires ; <see cref="Rang"/> = position dans la tâche, fin de liste si absent)
/// ou modification (tâche, type et rang ignorés ; <see cref="Version"/> exigée). Le statut initial est celui du workflow du type.
/// <see cref="EstBloquant"/> : tant que ce ticket n'est pas terminé, la tâche ne peut pas être clôturée.
/// </summary>
public sealed record SaisieTicketDto(
    string Titre,
    Guid? TacheId = null,
    Guid? TypeTicketId = null,
    string? Description = null,
    PrioriteProjet Priorite = PrioriteProjet.Normale,
    SeveriteDeTicket? Severite = null,
    bool EstBloquant = false,
    string? Environnement = null,
    string? EtapesReproduction = null,
    string? CriteresAcceptation = null,
    decimal? EstimationH = null,
    decimal? ResteAFaireH = null,
    DateOnly? DateEcheance = null,
    Guid? AssigneId = null,
    int? Rang = null,
    uint Version = 0);
