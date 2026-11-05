using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Services.Generation;

public interface IEnvoiGitlabService
{
    /// <summary>
    /// Droit du suivi (403 / 422), génération complète (mêmes fichiers que le ZIP), puis envoi dans le dépôt Backend du projet : branche dédiée
    /// créée depuis <c>main</c>, un seul commit (create si le fichier n'existe pas, sinon update ; un fichier « une seule fois » déjà présent est
    /// laissé tel quel), merge request ouverte vers <c>main</c>. Rend l'URL de la merge request. Modèle incohérent, dépôt non lié ou chemin refusé :
    /// 422 ; échec GitLab : <c>GitlabException</c> (502).
    /// </summary>
    Task<string> EnvoyerAsync(ContexteEcriture c, ModeleDomaine complet, CancellationToken ct = default);
}
