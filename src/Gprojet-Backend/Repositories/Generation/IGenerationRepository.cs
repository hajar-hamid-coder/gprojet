using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Repositories.Generation;

/// <summary>
/// Lectures du générateur de code (non suivies) : configuration du projet, templates surchargés, correspondances de types ; ajout d'une exécution.
/// </summary>
public interface IGenerationRepository
{
    Task<ConfigGeneration?> ObtenirConfigAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Templates globaux (<c>config_id</c> NULL) et, si <paramref name="configId"/> est fourni, ceux de cette configuration.</summary>
    Task<IReadOnlyList<TemplateGeneration>> ListerTemplatesAsync(Guid? configId, CancellationToken ct = default);

    /// <summary>Types physiques par type logique pour une cible (<c>modelisation.correspondance_type</c>).</summary>
    Task<IReadOnlyDictionary<TypeLogique, string>> CorrespondancesAsync(CibleCorrespondance cible, CancellationToken ct = default);

    void AjouterExecution(ExecutionGeneration execution);
}
