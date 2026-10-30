using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Associations d'un modèle et leurs pattes. Droits et statuts comme <see cref="IModeleService"/> ; entité d'une patte hors du modèle,
/// association réflexive (une entité sur plusieurs pattes) dont une patte n'a pas de rôle ou dont deux pattes de la même entité ont le
/// même rôle, rôle non snake_case : 422 ; nom technique déjà pris dans le modèle : 409. Les pattes de l'association sont chargées.
/// </summary>
public interface IAssociationService
{
    Task CreerAsync(ContexteEcriture c, Association saisie, CancellationToken ct = default);

    Task ModifierAsync(ContexteEcriture c, Association association, CancellationToken ct = default);

    /// <summary>Supprime l'association, ses pattes et ses attributs.</summary>
    Task SupprimerAsync(ContexteEcriture c, Association association, CancellationToken ct = default);

    Task AjouterPatteAsync(ContexteEcriture c, Association association, Patte saisie, CancellationToken ct = default);

    Task ModifierPatteAsync(ContexteEcriture c, Association association, Patte patte, CancellationToken ct = default);

    Task SupprimerPatteAsync(ContexteEcriture c, Patte patte, CancellationToken ct = default);
}
