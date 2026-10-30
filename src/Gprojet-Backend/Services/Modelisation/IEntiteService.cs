using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Entités d'un modèle. Droits et statuts comme <see cref="IModeleService"/> ; module, parent d'héritage ou attribut libellé hors du
/// modèle, héritage cyclique, nom non snake_case : 422 ; nom technique déjà pris dans le module : 409 ; suppression d'une entité
/// parente d'une autre : 409 (attributs, pattes, index et méthodes de l'entité partent avec elle).
/// </summary>
public interface IEntiteService
{
    Task CreerAsync(ContexteEcriture c, Entite saisie, CancellationToken ct = default);

    Task ModifierAsync(ContexteEcriture c, Entite entite, CancellationToken ct = default);

    /// <summary>L'entité doit avoir été chargée avec ses descendants (<c>ObtenirEntiteCompleteAsync</c>).</summary>
    Task SupprimerAsync(ContexteEcriture c, Entite entite, CancellationToken ct = default);
}
