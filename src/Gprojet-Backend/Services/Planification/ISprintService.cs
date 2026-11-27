using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Mode Scrum : sprints d'une phase (mode hybride). Le projet doit avoir été chargé avec son équipe ; aucun enregistrement ici. Écriture : mêmes droits
/// que le suivi du projet (403, 422 si clos).
/// Sprint : dates et phase modifiables tant qu'il est PLANIFIE (422 ensuite), dans les dates prévues de la phase si elles existent et sans recouvrir
/// un autre sprint de la même phase (422) ; suppression et retrait de ticket : PLANIFIE seulement. Un seul sprint EN_COURS par projet (409) ;
/// la clôture fige les points engagés et terminés (vélocité). Équipe : membres actifs du projet (422), disponibilité en jours-homme ; la capacité du
/// sprint est la somme des disponibilités. Un ticket n'est que dans un sprint non clôturé à la fois (409). Planning poker : un vote par agent (le
/// dernier compte), refusé une fois les votes révélés (422) ; les points se valident après la révélation ; un nouveau tour efface les votes.
/// Rétrospective : points BIEN / A_AMELIORER / ACTION ; une action devient un ticket une seule fois (409).
/// </summary>
public interface ISprintService
{
    /// <summary>Numérote et ajoute <paramref name="saisie"/> (entité porteuse : nom, objectif, dates) comme sprint de <paramref name="phase"/>.</summary>
    Task CreerAsync(Projet projet, Phase phase, Sprint saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Nom et objectif toujours ; phase et dates seulement si le sprint est PLANIFIE.</summary>
    Task ModifierAsync(Projet projet, Sprint existant, Phase phase, Sprint saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerAsync(Projet projet, Sprint sprint, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Remplace l'équipe ; une disponibilité absente vaut les jours ouvrés du sprint moins les absences de l'agent.</summary>
    Task DefinirMembresAsync(Projet projet, Sprint sprint, IReadOnlyList<(Guid AgentId, decimal? DisponibiliteJh)> membres, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task AjouterTicketAsync(Projet projet, Sprint sprint, Ticket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task RetirerTicketAsync(Projet projet, Sprint sprint, SprintTicket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task DemarrerAsync(Projet projet, Sprint sprint, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task CloturerAsync(Projet projet, Sprint sprint, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Vote (ou remplace le vote) de l'acteur sur le ticket de sprint.</summary>
    Task VoterAsync(Projet projet, Sprint sprint, SprintTicket ticket, decimal valeur, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Rend les votes visibles de tous (422 sans vote).</summary>
    Task RevelerAsync(Projet projet, Sprint sprint, SprintTicket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Efface les votes et les cache de nouveau ; les points déjà retenus restent.</summary>
    Task NouveauTourAsync(Projet projet, Sprint sprint, SprintTicket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Retient <paramref name="points"/> pour le ticket (votes révélés, 422 sinon).</summary>
    Task ValiderPointsAsync(Projet projet, Sprint sprint, SprintTicket ticket, decimal points, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>État du poker pour <paramref name="lecteurId"/> : avant la révélation, seul son propre vote est visible.</summary>
    Task<EtatPoker> EtatPokerAsync(SprintTicket ticket, Guid lecteurId, CancellationToken ct = default);

    Task AjouterPointAsync(Projet projet, Sprint sprint, PointRetrospective saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerPointAsync(Projet projet, PointRetrospective point, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Crée le ticket de l'action dans <paramref name="tache"/> (règles de création des tickets) et le lie au point.</summary>
    Task ActionVersTicketAsync(Projet projet, PointRetrospective point, Tache tache, Ticket saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Burndown, burnup et flux cumulé : un <see cref="JourSprint"/> par jour ouvré du sprint.</summary>
    Task<IReadOnlyList<JourSprint>> SuivreAsync(Sprint sprint, CancellationToken ct = default);
}
