using Gprojet.Backend.Common;
using Gprojet.Backend.Entities;
using Gprojet.Backend.Entities.Conception;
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

    /// <summary>Écrans du projet liés à une entité, avec champs ordonnés (attribut chargé) et actions (non suivis) : fiches écran du modèle de rendu.</summary>
    Task<IReadOnlyList<Ecran>> ListerEcransAsync(Guid projetId, CancellationToken ct = default);

    void AjouterExecution(ExecutionGeneration execution);

    void Ajouter(EntiteAuditable entite);

    /// <summary>Suppression logique (convertie par l'intercepteur d'audit).</summary>
    void Supprimer(EntiteAuditable entite);

    /// <summary>Jeton de concurrence attendu (xmin lu par le client).</summary>
    void AppliquerVersionAttendue(EntiteAuditable entite, uint version);

    /// <summary>Configuration du projet, suivie (modification).</summary>
    Task<ConfigGeneration?> ObtenirConfigSuivieAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Surcharge du template <paramref name="nom"/> propre à la configuration (la plus récente), suivie.</summary>
    Task<TemplateGeneration?> ObtenirSurchargeSuivieAsync(Guid configId, string nom, CancellationToken ct = default);

    /// <summary>Exécutions des modèles du projet (celles du modèle <paramref name="modeleId"/> si fourni), les plus récentes d'abord.</summary>
    Task<PageResultat<ExecutionGenerationResume>> ListerExecutionsAsync(Guid projetId, Guid? modeleId, PageRequete page, CancellationToken ct = default);
}
