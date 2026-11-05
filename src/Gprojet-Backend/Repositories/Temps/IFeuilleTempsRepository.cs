using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Temps;

namespace Gprojet.Backend.Repositories.Temps;

/// <summary>Repository de l'agrégat Feuille de temps (feuille + saisies). Tâches et tickets ne sont lus qu'à travers le périmètre.</summary>
public interface IFeuilleTempsRepository
{
    /// <summary>Feuille de la semaine avec ses saisies triées par date (lecture seule), sinon null.</summary>
    Task<FeuilleTemps?> ObtenirAvecSaisiesAsync(Guid agentId, DateOnly semaine, CancellationToken ct = default);

    /// <summary>
    /// Verrou transactionnel (agent, semaine) qui sérialise toute écriture sur la feuille, même pas encore créée, puis la feuille suivie (ou null).
    /// Dans la transaction du cas d'usage.
    /// </summary>
    Task<FeuilleTemps?> VerrouillerAsync(Guid agentId, DateOnly semaine, CancellationToken ct = default);

    /// <summary>Saisie de l'agent suivie avec sa feuille, après le verrou de la feuille ; null si elle n'est pas la sienne. Dans la transaction du cas d'usage.</summary>
    Task<SaisieTemps?> ObtenirVerrouilleeAsync(Guid saisieId, Guid agentId, CancellationToken ct = default);

    /// <summary>Total d'heures déjà saisies par l'agent ce jour, hors la saisie <paramref name="sauf"/>.</summary>
    Task<decimal> TotalJourAsync(Guid agentId, DateOnly jour, Guid? sauf, CancellationToken ct = default);

    /// <summary>Vrai si l'agent a déjà une saisie de source GITLAB portant cette référence (idempotence des webhooks).</summary>
    Task<bool> SaisieGitlabExisteAsync(Guid agentId, string reference, CancellationToken ct = default);

    Task<Tache?> ObtenirTacheAsync(Guid tacheId, Perimetre perimetre, CancellationToken ct = default);

    Task<Ticket?> ObtenirTicketAsync(Guid ticketId, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Vrai si l'agent est membre du projet à la date <paramref name="jour"/>.</summary>
    Task<bool> EstMembreAsync(Guid projetId, Guid agentId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Feuille d'id donné avec ses saisies triées (lecture seule), sinon null.</summary>
    Task<FeuilleTemps?> ObtenirAvecSaisiesAsync(Guid feuilleId, CancellationToken ct = default);

    /// <summary>Comme <see cref="VerrouillerAsync"/> à partir de l'id de la feuille ; null si elle n'existe pas. Dans la transaction du cas d'usage.</summary>
    Task<FeuilleTemps?> VerrouillerParIdAsync(Guid feuilleId, CancellationToken ct = default);

    /// <summary>Vrai si la feuille porte au moins une saisie.</summary>
    Task<bool> ASaisieAsync(Guid feuilleId, CancellationToken ct = default);

    /// <summary>
    /// Entité de rattachement de l'agent pendant la semaine (H-118) : celle du rattachement historisé couvrant le lundi, sinon du premier
    /// qui commence dans la semaine ; null si aucun. Même règle que le filtre par chemins des listes ci-dessous.
    /// </summary>
    Task<EntiteOrganisationnelle?> ObtenirEntiteDeRattachementAsync(Guid agentId, DateOnly semaine, CancellationToken ct = default);

    /// <summary>Feuilles SOUMISE dont l'entité de rattachement de la semaine est sous un des <paramref name="chemins"/>, hors celles de <paramref name="sauf"/>.</summary>
    Task<IReadOnlyList<FeuilleAValider>> ListerAValiderAsync(IReadOnlyList<string> chemins, Guid sauf, CancellationToken ct = default);

    /// <summary>Feuilles VALIDEE (suivies) sous les <paramref name="chemins"/>, de lundi compris entre <paramref name="premierLundi"/> et <paramref name="dernierLundi"/>.</summary>
    Task<IReadOnlyList<FeuilleTemps>> ListerValideesAsync(IReadOnlyList<string> chemins, DateOnly premierLundi, DateOnly dernierLundi, CancellationToken ct = default);

    /// <summary>Heures des saisies datées de [<paramref name="debut"/>, <paramref name="fin"/>] sur feuilles VALIDEE ou VERROUILLEE sous les <paramref name="chemins"/>.</summary>
    Task<IReadOnlyList<LigneConsolidationTemps>> ConsoliderAsync(IReadOnlyList<string> chemins, DateOnly debut, DateOnly fin, CancellationToken ct = default);

    void Ajouter(FeuilleTemps feuille);

    void AjouterSaisie(SaisieTemps saisie);

    void SupprimerSaisie(SaisieTemps saisie);

    void AppliquerVersionAttendue(SaisieTemps saisie, uint version);
}
