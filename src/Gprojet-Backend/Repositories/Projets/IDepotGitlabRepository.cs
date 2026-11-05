using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Repositories.Projets;

/// <summary>Dépôts GitLab liés aux projets. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IDepotGitlabRepository
{
    Task<IReadOnlyList<DepotGitlab>> ListerAsync(Guid projetId, CancellationToken ct = default);

    void Ajouter(DepotGitlab depot);
}
