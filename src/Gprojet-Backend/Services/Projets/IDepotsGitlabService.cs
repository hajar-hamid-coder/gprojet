using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Projets;

public interface IDepotsGitlabService
{
    /// <summary>
    /// Crée le groupe GitLab du projet puis ses dépôts manquants (backend, frontend, infra) : branche <c>main</c> protégée et modèle de
    /// merge request. <paramref name="apresChaqueDepot"/> enregistre chaque lien dès sa création : en cas d'échec GitLab, un nouvel appel
    /// reprend là où le précédent s'est arrêté. Lève <c>GitlabException</c> en cas d'échec.
    /// </summary>
    Task ProvisionnerAsync(Projet projet, Func<DepotGitlab, CancellationToken, Task> apresChaqueDepot, CancellationToken ct = default);
}
