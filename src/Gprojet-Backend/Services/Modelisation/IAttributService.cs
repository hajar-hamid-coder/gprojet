using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Attributs d'une entité ou d'une association : un propriétaire unique (entité XOR association). Droits et statuts comme
/// <see cref="IModeleService"/> ; propriétaire ambigu, nom non snake_case, types incohérents (longueur, précision, échelle, énumération),
/// énumération hors du modèle, expression régulière invalide : 422 ; nom technique déjà pris chez le propriétaire : 409.
/// </summary>
public interface IAttributService
{
    /// <summary>Crée l'attribut chez exactement l'un de <paramref name="entite"/> et <paramref name="association"/>.</summary>
    Task CreerAsync(ContexteEcriture c, Entite? entite, Association? association, Attribut saisie, CancellationToken ct = default);

    Task ModifierAsync(ContexteEcriture c, Attribut attribut, CancellationToken ct = default);

    /// <summary>Supprime l'attribut et ses lignes d'index ; l'attribut libellé de <paramref name="entite"/> est vidé s'il le désignait.</summary>
    Task SupprimerAsync(ContexteEcriture c, Entite? entite, Attribut attribut, CancellationToken ct = default);
}
