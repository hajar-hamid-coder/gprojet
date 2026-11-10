using Gprojet.Backend.Entities.Exigences;

namespace Gprojet.Backend.Repositories.Exigences;

/// <summary>Exigences d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IExigenceRepository
{
    /// <summary>Verrou transactionnel des conversions et de la numérotation du projet (même clé que <see cref="ProchainNumeroAsync"/>) : à prendre AVANT tout contrôle d'existence.</summary>
    Task VerrouillerAsync(Guid projetId, CancellationToken ct = default);

    Task<IReadOnlyList<Exigence>> ListerAsync(Guid projetId, CancellationToken ct = default);

    Task<bool> ExisteParPostItAsync(Guid postItId, CancellationToken ct = default);

    Task<bool> ExisteParIdeeAsync(Guid ideeId, CancellationToken ct = default);

    /// <summary>Numéro de l'exigence issue de chaque post-it de la session (post-its non convertis absents).</summary>
    Task<IReadOnlyDictionary<Guid, int>> NumerosParPostItAsync(Guid sessionId, CancellationToken ct = default);

    Task<int?> NumeroDuPostItAsync(Guid postItId, CancellationToken ct = default);

    /// <summary>Prochain numéro EXG du projet, sous verrou transactionnel (supprimées comprises).</summary>
    Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default);

    void Ajouter(Exigence exigence);
}
