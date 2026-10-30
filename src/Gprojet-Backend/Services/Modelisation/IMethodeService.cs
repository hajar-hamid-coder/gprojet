using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Méthodes d'une entité et leurs paramètres. Droits et statuts comme <see cref="IModeleService"/> ; identifiant invalide, valeur par
/// défaut sur un paramètre obligatoire, paramètre obligatoire après un optionnel : 422 ; nom de paramètre déjà pris : 409.
/// </summary>
public interface IMethodeService
{
    Task CreerAsync(ContexteEcriture c, Entite entite, Methode saisie, CancellationToken ct = default);

    Task ModifierAsync(ContexteEcriture c, Methode methode, CancellationToken ct = default);

    /// <summary>Supprime la méthode et ses paramètres.</summary>
    Task SupprimerAsync(ContexteEcriture c, Methode methode, CancellationToken ct = default);

    Task AjouterParametreAsync(ContexteEcriture c, Methode methode, ParametreMethode saisie, CancellationToken ct = default);

    Task ModifierParametreAsync(ContexteEcriture c, Methode methode, ParametreMethode parametre, CancellationToken ct = default);

    Task SupprimerParametreAsync(ContexteEcriture c, ParametreMethode parametre, CancellationToken ct = default);
}
