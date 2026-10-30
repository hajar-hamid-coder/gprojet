using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Modèles de domaine d'un projet (versions successives) et leurs modules. Le projet est chargé avec son équipe et verrouillé ;
/// les entités saisies sont déjà renseignées par l'orchestration, aucun enregistrement ici. Écriture : droit du suivi de projet (403),
/// projet clos ou archivé, modèle non brouillon ou règle de nommage violée : 422 ; code déjà pris : 409 ; suppression d'un parent non vide : 409.
/// </summary>
public interface IModeleService
{
    /// <summary>Crée la version suivante du projet (numéro = dernier + 1, statut BROUILLON).</summary>
    Task CreerAsync(ContexteEcriture c, ModeleDomaine saisie, CancellationToken ct = default);

    Task ModifierAsync(ContexteEcriture c, CancellationToken ct = default);

    /// <summary>Suppression logique, refusée (409) si le modèle contient des modules ou des associations.</summary>
    Task SupprimerAsync(ContexteEcriture c, CancellationToken ct = default);

    Task CreerModuleAsync(ContexteEcriture c, Module saisie, CancellationToken ct = default);

    Task ModifierModuleAsync(ContexteEcriture c, Module unModule, CancellationToken ct = default);

    /// <summary>Suppression logique, refusée (409) si le module contient des entités ou des énumérations.</summary>
    Task SupprimerModuleAsync(ContexteEcriture c, Module unModule, CancellationToken ct = default);
}
