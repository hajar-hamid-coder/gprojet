using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Repositories.Planification;

/// <summary>Repository de l'agrégat règle d'automatisation (la règle, ses actions et son journal d'exécution). Le périmètre du projet est contrôlé en amont.</summary>
public interface IAutomatisationRepository
{
    /// <summary>Règles du projet avec leurs actions par ordre, de la plus ancienne à la plus récente (lecture seule).</summary>
    Task<IReadOnlyList<RegleAutomatisation>> ListerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Règle du projet, suivie, avec ses actions ; null si absente ou d'un autre projet.</summary>
    Task<RegleAutomatisation?> ObtenirAsync(Guid projetId, Guid regleId, CancellationToken ct = default);

    /// <summary>Règles actives du projet pour ce déclencheur, avec leurs actions (lecture seule).</summary>
    Task<IReadOnlyList<RegleAutomatisation>> ListerActivesAsync(Guid projetId, DeclencheurAutomatisation declencheur, CancellationToken ct = default);

    /// <summary>Lecture technique du job système, hors périmètre utilisateur : règles TICKET_INACTIF actives des projets ni clos ni archivés (lecture seule).</summary>
    Task<IReadOnlyList<RegleAutomatisation>> ListerActivesTemporellesAsync(CancellationToken ct = default);

    /// <summary>
    /// Moteur (événement ou job, hors requête utilisateur) : verrouille le projet (<c>FOR UPDATE</c>, sérialisé avec les écritures de tickets)
    /// et le renvoie suivi avec son équipe ; null s'il n'existe pas. Le projet vient toujours d'une règle ou d'un événement de ce projet.
    /// </summary>
    Task<Projet?> VerrouillerProjetAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Vrai si le statut (non supprimé) appartient à un workflow de tickets.</summary>
    Task<bool> EstStatutDeTicketAsync(Guid statutId, CancellationToken ct = default);

    /// <summary>Vrai si les deux statuts appartiennent au même workflow.</summary>
    Task<bool> MemeWorkflowAsync(Guid statutId, Guid autreStatutId, CancellationToken ct = default);

    Task<bool> TypeTicketExisteAsync(Guid typeTicketId, CancellationToken ct = default);

    /// <summary>Instant du dernier changement de statut de chaque ticket relevé dans l'historique d'audit (tickets sans changement : absents).</summary>
    Task<IReadOnlyDictionary<Guid, DateTimeOffset>> DerniersChangementsStatutAsync(IReadOnlyCollection<Guid> ticketIds, CancellationToken ct = default);

    /// <summary>Catégorie de chaque statut, y compris supprimé.</summary>
    Task<IReadOnlyDictionary<Guid, CategorieStatut>> CategoriesAsync(IReadOnlyCollection<Guid> statutIds, CancellationToken ct = default);

    /// <summary>Instant de la dernière exécution réussie de la règle sur le ticket, ou null.</summary>
    Task<DateTimeOffset?> DerniereReussiteAsync(Guid regleId, Guid ticketId, CancellationToken ct = default);

    /// <summary>Journal d'exécution du projet, du plus récent au plus ancien, limité à <paramref name="limite"/> lignes (lecture seule).</summary>
    Task<IReadOnlyList<ExecutionAutomatisation>> ListerExecutionsAsync(Guid projetId, int limite, CancellationToken ct = default);

    void Ajouter(RegleAutomatisation regle);

    void Supprimer(RegleAutomatisation regle);

    void SupprimerAction(ActionAutomatisation action);

    void AjouterExecution(ExecutionAutomatisation execution);
}
