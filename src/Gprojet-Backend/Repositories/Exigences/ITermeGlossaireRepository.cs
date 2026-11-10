using Gprojet.Backend.Entities.Exigences;

namespace Gprojet.Backend.Repositories.Exigences;

/// <summary>Glossaire d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface ITermeGlossaireRepository
{
    Task<IReadOnlyList<TermeGlossaire>> ListerAsync(Guid projetId, CancellationToken ct = default);

    Task<TermeGlossaire?> ObtenirAsync(Guid projetId, Guid termeId, CancellationToken ct = default);

    /// <summary>Verrou transactionnel du glossaire du projet : à prendre avant <see cref="ExisteAsync"/> (deux créations simultanées se sérialisent).</summary>
    Task VerrouillerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Terme déjà défini dans le projet (insensible à la casse, termes supprimés exclus), hors <paramref name="sauf"/>.</summary>
    Task<bool> ExisteAsync(Guid projetId, string terme, Guid? sauf, CancellationToken ct = default);

    void Ajouter(TermeGlossaire terme);

    void Supprimer(TermeGlossaire terme);
}
