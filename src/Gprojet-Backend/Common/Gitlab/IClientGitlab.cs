namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Client de l'API GitLab v4 (implémentation dans l'Infrastructure). Toute erreur remonte en <see cref="GitlabException"/>.</summary>
public interface IClientGitlab
{
    Task<IReadOnlyList<GitlabProjet>> ListerProjetsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<GitlabIssue>> ListerIssuesAsync(long projetId, CancellationToken ct = default);

    Task<GitlabGroupe> CreerGroupeAsync(string nom, string chemin, CancellationToken ct = default);

    /// <summary>Crée un dépôt privé dans le groupe, initialisé avec un README (la branche <c>main</c> existe donc).</summary>
    Task<GitlabProjet> CreerDepotAsync(long groupeId, string nom, string chemin, string description, CancellationToken ct = default);

    /// <summary>Protège la branche : push et merge réservés aux mainteneurs. Déjà protégée (409) = succès.</summary>
    Task ProtegerBrancheAsync(long depotId, string branche, CancellationToken ct = default);

    /// <summary>Crée un fichier texte par un commit sur la branche.</summary>
    Task CreerFichierAsync(long depotId, string branche, string chemin, string contenu, string messageCommit, CancellationToken ct = default);

    /// <summary>Tous les fichiers et dossiers de la branche (récursif, paginé).</summary>
    Task<IReadOnlyList<GitlabEntreeArbre>> ListerArbreAsync(long depotId, string branche, CancellationToken ct = default);

    Task CreerBrancheAsync(long depotId, string branche, string depuis, CancellationToken ct = default);

    /// <summary>Un seul commit portant toutes les actions (create / update) sur la branche.</summary>
    Task CommiterAsync(long depotId, string branche, string message, IReadOnlyList<GitlabActionFichier> actions, CancellationToken ct = default);

    Task<GitlabMergeRequest> CreerMergeRequestAsync(long depotId, string source, string cible, string titre, string description, CancellationToken ct = default);
}
