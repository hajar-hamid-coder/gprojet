namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Client de l'API GitLab v4 (implémentation dans l'Infrastructure). Toute erreur remonte en <see cref="GitlabException"/>.</summary>
public interface IClientGitlab
{
    /// <summary>Faux tant que l'URL ou le jeton manque : les vues peuvent alors afficher un état vide au lieu d'une erreur.</summary>
    bool EstConfigure { get; }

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

    /// <summary>Branches dont le nom commence par <paramref name="prefixe"/>.</summary>
    Task<IReadOnlyList<GitlabBranche>> ListerBranchesAsync(long depotId, string prefixe, CancellationToken ct = default);

    /// <summary>Commits propres à la branche (absents de <paramref name="reference"/>).</summary>
    Task<IReadOnlyList<GitlabCommit>> ListerCommitsDeBrancheAsync(long depotId, string branche, string reference, CancellationToken ct = default);

    /// <summary>Merge requests (tous états) dont la source est la branche.</summary>
    Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDeBrancheAsync(long depotId, string branche, CancellationToken ct = default);

    /// <summary>Dernier pipeline de la branche, ou null s'il n'y en a pas.</summary>
    Task<GitlabPipeline?> DernierPipelineAsync(long depotId, string branche, CancellationToken ct = default);

    /// <summary>Crée un pipeline sur la référence (tag ou branche) avec des variables ; renvoie le pipeline créé.</summary>
    Task<GitlabPipeline> CreerPipelineAsync(long depotId, string reference, IReadOnlyDictionary<string, string> variables, CancellationToken ct = default);

    Task<IReadOnlyList<GitlabTag>> ListerTagsAsync(long depotId, CancellationToken ct = default);

    Task CreerTagAsync(long depotId, string tag, string reference, CancellationToken ct = default);

    /// <summary>Release du tag, rattachée aux milestones désignés par leur titre.</summary>
    Task CreerReleaseAsync(long depotId, string tag, string titre, string description, IReadOnlyList<string> milestones, CancellationToken ct = default);

    /// <summary>Merge requests (tous états) associées au commit.</summary>
    Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDuCommitAsync(long depotId, string commit, CancellationToken ct = default);

    Task<IReadOnlyList<GitlabMilestone>> ListerMilestonesAsync(long depotId, CancellationToken ct = default);

    Task<GitlabMilestone> CreerMilestoneAsync(long depotId, string titre, string description, CancellationToken ct = default);
}
