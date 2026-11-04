using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>Configuration de génération d'un projet (une au plus) ; absente, la génération utilise les valeurs par défaut.</summary>
public interface IConfigGenerationService
{
    Task<ConfigGeneration?> LireAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>
    /// Droit du suivi du projet (403 / 422), puis création de la configuration si le projet n'en a pas ou modification de la configuration suivie
    /// (<paramref name="versionAttendue"/> : jeton de concurrence, 409 si dépassé). Rend l'entité suivie, à valider par l'appelant.
    /// </summary>
    Task<ConfigGeneration> EnregistrerAsync(ContexteEcriture c, ConfigGeneration saisie, uint versionAttendue, CancellationToken ct = default);

    /// <summary>Remet la configuration aux valeurs par défaut (conserve ses templates) ; rend null si le projet n'en a pas.</summary>
    Task<ConfigGeneration?> ReinitialiserAsync(ContexteEcriture c, CancellationToken ct = default);
}
