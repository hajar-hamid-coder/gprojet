using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Repositories.Securite;

/// <summary>Vulnérabilités d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IVulnerabiliteRepository
{
    Task<IReadOnlyList<Vulnerabilite>> ListerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Empreintes des constats déjà importés (non supprimés) du projet.</summary>
    Task<HashSet<string>> EmpreintesAsync(Guid projetId, CancellationToken ct = default);

    void Ajouter(Vulnerabilite vulnerabilite);
}
