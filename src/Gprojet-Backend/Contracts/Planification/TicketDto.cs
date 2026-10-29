using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Ticket d'une tâche. <see cref="Numero"/> = « code du projet - T n » (n compteur du projet, jamais réutilisé) ; <see cref="Rang"/> = position 1..n dans la tâche.</summary>
public sealed record TicketDto(
    Guid Id,
    Guid ProjetId,
    Guid TacheId,
    string Numero,
    Guid TypeTicketId,
    Guid StatutId,
    string Titre,
    string? Description,
    PrioriteProjet Priorite,
    SeveriteDeTicket? Severite,
    int Rang,
    bool EstBloquant,
    string? Environnement,
    string? EtapesReproduction,
    string? CriteresAcceptation,
    decimal? EstimationH,
    decimal? ResteAFaireH,
    DateOnly? DateEcheance,
    Guid? AssigneId,
    Guid RapporteurId,
    uint Version);
