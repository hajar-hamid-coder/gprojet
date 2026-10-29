using Gprojet.Backend.Entities.Temps;

namespace Gprojet.Backend.Repositories.Temps;

/// <summary>Repository de l'agrégat Chronomètre (au plus un actif par agent).</summary>
public interface IChronometreRepository
{
    /// <summary>Verrou transactionnel de l'agent qui sérialise démarrages et arrêts. Dans la transaction du cas d'usage, avant le verrou de feuille.</summary>
    Task VerrouillerAsync(Guid agentId, CancellationToken ct = default);

    /// <summary>Chronomètre actif de l'agent (suivi), sinon null.</summary>
    Task<Chronometre?> ObtenirActifAsync(Guid agentId, CancellationToken ct = default);

    void Ajouter(Chronometre chronometre);

    void Supprimer(Chronometre chronometre);
}
