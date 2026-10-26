using Microsoft.AspNetCore.Authorization;

namespace Gprojet.Backend.Web.Auth;

/// <summary>
/// Exigence de la politique PeutVoirProjet : le projet désigné par la valeur de route <see cref="ValeurDeRoute"/> est dans le
/// périmètre courant. Sans cette valeur (liste, création), l'exigence est satisfaite : la liste est filtrée par le périmètre.
/// </summary>
public sealed class ProjetVisibleRequirement : IAuthorizationRequirement
{
    public const string ValeurDeRoute = "projetId";
}
