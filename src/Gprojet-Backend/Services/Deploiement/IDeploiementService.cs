using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Deploiement;

/// <summary>
/// Déploiements d'une version (tag GitLab) sur un environnement. Mise en ligne = création d'un pipeline GitLab sur le tag avec les variables
/// <c>DEPLOY_ENV</c> (type d'environnement en minuscules) et <c>DEPLOY_VERSION</c> ; le job de déploiement du <c>.gitlab-ci.yml</c> s'y branche par
/// <c>rules</c>. Aucun enregistrement ici (le cas d'usage s'en charge). Le jeton GitLab n'apparaît jamais dans un message.
/// </summary>
public interface IDeploiementService
{
    /// <summary>
    /// Contrôles puis exécution <c>EN_COURS</c> ajoutée. Écriture sur le projet (403 observateur, 422 projet clos), tag invalide (400), PROD réservé
    /// aux chefs hiérarchiques (403), GitLab non configuré ou sans dépôt (422), déjà un déploiement en cours sur l'environnement (409).
    /// </summary>
    Task<ExecutionDeploiement> PreparerAsync(Projet projet, Environnement environnement, string version, Perimetre perimetre, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>
    /// Calcule les tickets inclus (fusionnés entre la dernière version réussie de l'environnement et celle-ci, dans le périmètre) puis crée le pipeline.
    /// Échec GitLab : l'exécution passe <c>ECHEC</c> (message sans jeton) et <c>GitlabException</c> est relancée ; l'appelant enregistre avant de la laisser remonter.
    /// </summary>
    Task DeclencherAsync(Projet projet, ExecutionDeploiement execution, Environnement environnement, Perimetre perimetre, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>
    /// Webhook pipeline : success = REUSSI, failed = ECHEC, canceled = ANNULE, sur l'exécution portant ce pipeline si elle est encore EN_COURS
    /// (rejeu ou état final déjà posé : rien). Renvoie vrai si l'exécution a changé.
    /// </summary>
    Task<bool> AppliquerPipelineAsync(string pipelineId, string statutGitlab, DateTimeOffset maintenant, CancellationToken ct = default);
}
