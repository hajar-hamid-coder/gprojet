using Gprojet.Backend.Common;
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

    Task<Tache?> ObtenirTacheAsync(Guid tacheId, Perimetre perimetre, CancellationToken ct = default);

    Task<Ticket?> ObtenirTicketAsync(Guid ticketId, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Vrai si l'agent est membre du projet à la date <paramref name="jour"/>.</summary>
    Task<bool> EstMembreAsync(Guid projetId, Guid agentId, DateOnly jour, CancellationToken ct = default);

    void Ajouter(FeuilleTemps feuille);

    void AjouterSaisie(SaisieTemps saisie);

    void SupprimerSaisie(SaisieTemps saisie);

    void AppliquerVersionAttendue(SaisieTemps saisie, uint version);
}
