using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Repositories.Securite;

/// <summary>Menaces STRIDE d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IMenaceRepository
{
    Task<IReadOnlyList<Menace>> ListerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Menace suivie par le contexte, ou null si elle n'appartient pas au projet.</summary>
    Task<Menace?> ObtenirAsync(Guid projetId, Guid menaceId, CancellationToken ct = default);

    Task<bool> DiagrammeDuProjetAsync(Guid projetId, Guid diagrammeId, CancellationToken ct = default);

    /// <summary>Numéro suivant du projet ; à appeler dans la transaction du cas d'usage.</summary>
    Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default);

    void Ajouter(Menace menace);
}
