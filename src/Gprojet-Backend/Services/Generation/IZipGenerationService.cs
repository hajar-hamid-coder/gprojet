using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Services.Generation;

public interface IZipGenerationService
{
    /// <summary>
    /// Droit du suivi du projet (403 / 422), génération complète (fichiers « une seule fois » compris : c'est une première génération) puis archive
    /// ZIP. Ajoute l'exécution (version du modèle, nombre de fichiers, SUCCES, ou ECHEC avec les erreurs) à valider par l'appelant.
    /// </summary>
    Task<ResultatZip> ProduireAsync(ContexteEcriture c, ModeleDomaine complet, CancellationToken ct = default);
}
