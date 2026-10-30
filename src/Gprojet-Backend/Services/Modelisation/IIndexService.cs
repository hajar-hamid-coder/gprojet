using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Index d'une entité et leurs attributs. Droits et statuts comme <see cref="IModeleService"/> ; nom non snake_case, attribut qui
/// n'appartient pas à l'entité de l'index : 422 ; nom d'index déjà pris sur l'entité, attribut déjà dans l'index : 409.
/// </summary>
public interface IIndexService
{
    Task CreerAsync(ContexteEcriture c, Entite entite, IndexEntite saisie, CancellationToken ct = default);

    Task ModifierAsync(ContexteEcriture c, IndexEntite index, CancellationToken ct = default);

    /// <summary>Supprime l'index et ses lignes d'attributs.</summary>
    Task SupprimerAsync(ContexteEcriture c, IndexEntite index, CancellationToken ct = default);

    Task AjouterAttributAsync(ContexteEcriture c, IndexEntite index, IndexAttribut saisie, CancellationToken ct = default);

    Task ModifierAttributAsync(ContexteEcriture c, IndexEntite index, IndexAttribut ligne, CancellationToken ct = default);

    Task SupprimerAttributAsync(ContexteEcriture c, IndexAttribut ligne, CancellationToken ct = default);
}
