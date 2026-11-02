using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Diagrammes MCD / classes d'un modèle : vues sur le modèle sémantique, qui reste la source de vérité (aucune règle sémantique ici).
/// Écriture : droit du suivi de projet (403), projet clos ou archivé, modèle figé : 422 (un modèle en validation ou validé reste
/// réorganisable). Élément d'un autre modèle ou d'un type non plaçable : 422 ; élément déjà placé sur le diagramme : 409.
/// Les éléments du diagramme sont chargés.
/// </summary>
public interface IDiagrammeService
{
    Task CreerAsync(ContexteEcriture c, Diagramme saisie, CancellationToken ct = default);

    /// <summary>
    /// Modification d'un diagramme (valeurs déjà appliquées) : on ne passe pas d'un diagramme MCD / classes à un diagramme documentaire (422).
    /// Diagramme documentaire : un lien vers un ticket d'un autre projet ou inexistant, ou vers une exigence (module absent), est refusé
    /// (422) sans révéler l'existence de la cible.
    /// </summary>
    Task ModifierAsync(ContexteEcriture c, Diagramme diagramme, TypeDiagramme ancienType, CancellationToken ct = default);

    /// <summary>Supprime le diagramme et ses éléments, jamais les éléments sémantiques.</summary>
    Task SupprimerAsync(ContexteEcriture c, Diagramme diagramme, CancellationToken ct = default);

    /// <summary>Place une entité, association ou énumération existante du modèle.</summary>
    Task AjouterElementAsync(ContexteEcriture c, Diagramme diagramme, ElementDiagramme saisie, CancellationToken ct = default);

    /// <summary>Place une association créée dans la même transaction (pas encore en base).</summary>
    Task PlacerAssociationAsync(ContexteEcriture c, Diagramme diagramme, Association association, ElementDiagramme saisie, CancellationToken ct = default);

    /// <summary>Contrôle le déplacement (position déjà appliquée) : seule la ligne de l'élément change.</summary>
    Task DeplacerElementAsync(ContexteEcriture c, CancellationToken ct = default);

    /// <summary>Retire l'élément du diagramme, sans toucher l'élément sémantique.</summary>
    Task RetirerElementAsync(ContexteEcriture c, ElementDiagramme element, CancellationToken ct = default);
}
