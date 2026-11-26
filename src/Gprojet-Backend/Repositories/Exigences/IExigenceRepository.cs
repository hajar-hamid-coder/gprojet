using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Exigences;

namespace Gprojet.Backend.Repositories.Exigences;

/// <summary>Exigences d'un projet. L'appelant a déjà vérifié la visibilité du projet (périmètre).</summary>
public interface IExigenceRepository
{
    /// <summary>Verrou transactionnel des conversions et de la numérotation du projet (même clé que <see cref="ProchainNumeroAsync"/>) : à prendre AVANT tout contrôle d'existence.</summary>
    Task VerrouillerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Exigences courantes du projet (une par numéro), triées par numéro.</summary>
    Task<IReadOnlyList<Exigence>> ListerAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Page des exigences courantes, filtrées ; <paramref name="recherche"/> porte sur le titre (insensible à la casse).</summary>
    Task<PageResultat<Exigence>> RechercherAsync(Guid projetId, TypeExigence? type, StatutExigence? statut, PrioriteExigence? priorite, string? recherche, PageRequete page, CancellationToken ct = default);

    /// <summary>Une version (courante ou non) du projet ; null si elle est d'un autre projet.</summary>
    Task<Exigence?> ObtenirAsync(Guid projetId, Guid exigenceId, CancellationToken ct = default);

    Task<Exigence?> ObtenirCouranteAsync(Guid projetId, int numero, CancellationToken ct = default);

    /// <summary>Toutes les versions du numéro, de la plus récente à la plus ancienne.</summary>
    Task<IReadOnlyList<Exigence>> ListerVersionsAsync(Guid projetId, int numero, CancellationToken ct = default);

    /// <summary>
    /// Retire immédiatement (SQL direct, avant l'insertion de la version suivante : l'unicité de la version courante) la version courante :
    /// non courante et obsolète, conservée en lecture seule.
    /// </summary>
    Task ArchiverAsync(Exigence courante, Guid acteurId, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>Rattache à <paramref name="nouvelle"/> (déjà ajoutée) les user stories et liens de traçabilité de l'ancienne version.</summary>
    Task ReaffecterAsync(Guid ancienneId, Exigence nouvelle, CancellationToken ct = default);

    Task<bool> ExisteParPostItAsync(Guid postItId, CancellationToken ct = default);

    Task<bool> ExisteParIdeeAsync(Guid ideeId, CancellationToken ct = default);

    /// <summary>Numéro de l'exigence issue de chaque post-it de la session (post-its non convertis absents).</summary>
    Task<IReadOnlyDictionary<Guid, int>> NumerosParPostItAsync(Guid sessionId, CancellationToken ct = default);

    Task<int?> NumeroDuPostItAsync(Guid postItId, CancellationToken ct = default);

    /// <summary>Prochain numéro EXG du projet, sous verrou transactionnel (supprimées comprises).</summary>
    Task<int> ProchainNumeroAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Lien de traçabilité exigence vers une cible (ici : un ticket d'anomalie de recette).</summary>
    void AjouterLien(LienTracabilite lien);

    void Ajouter(Exigence exigence);

    void Supprimer(Exigence exigence);
}
