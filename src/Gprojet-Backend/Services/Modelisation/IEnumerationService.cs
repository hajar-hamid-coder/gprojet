using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Énumérations d'un modèle et leurs valeurs. Droits et statuts comme <see cref="IModeleService"/> ; module hors du modèle, valeur
/// incohérente avec le stockage (ENTIER exige une valeur, TEXTE n'en admet pas) : 422 ; nom technique, code ou valeur déjà pris : 409 ;
/// suppression d'une énumération utilisée par un attribut : 409 (ses valeurs partent avec elle).
/// </summary>
public interface IEnumerationService
{
    Task CreerAsync(ContexteEcriture c, Enumeration saisie, CancellationToken ct = default);

    /// <summary>Contrôle l'énumération modifiée (module, unicité, cohérence de ses valeurs avec le stockage).</summary>
    Task ModifierAsync(ContexteEcriture c, Enumeration enumeration, CancellationToken ct = default);

    Task SupprimerAsync(ContexteEcriture c, Enumeration enumeration, CancellationToken ct = default);

    Task AjouterValeurAsync(ContexteEcriture c, Enumeration enumeration, ValeurEnumeration saisie, CancellationToken ct = default);

    Task ModifierValeurAsync(ContexteEcriture c, Enumeration enumeration, ValeurEnumeration valeur, CancellationToken ct = default);

    Task SupprimerValeurAsync(ContexteEcriture c, ValeurEnumeration valeur, CancellationToken ct = default);
}
