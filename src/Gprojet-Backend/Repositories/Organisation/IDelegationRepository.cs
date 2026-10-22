using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Repositories.Organisation;

/// <summary>Repository de l'agrégat Délégation.</summary>
public interface IDelegationRepository
{
    Task<Delegation?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Délégations non révoquées données ou reçues par l'agent, les plus récentes d'abord.</summary>
    Task<IReadOnlyList<Delegation>> ListerAsync(Guid agentId, CancellationToken ct = default);

    /// <summary>
    /// Délégations reçues, couvrant <paramref name="jour"/>, sur une entité active dont le délégant est toujours le responsable
    /// (<see cref="DelegationsActives.Recues"/>). L'entité est chargée.
    /// </summary>
    Task<IReadOnlyList<Delegation>> ListerActivesRecuesAsync(Guid delegataireId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Existe-t-il une délégation reçue active à <paramref name="jour"/> (<see cref="DelegationsActives.Recues"/>) ?</summary>
    Task<bool> ExisteActiveRecueAsync(Guid delegataireId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Délégation avec délégant, délégataire et entité chargés (pour les libellés du DTO).</summary>
    Task<Delegation?> ObtenirAvecLibellesAsync(Guid id, CancellationToken ct = default);

    void Ajouter(Delegation delegation);

    void Supprimer(Delegation delegation);
}
