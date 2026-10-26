using Gprojet.Backend.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Gprojet.Backend.Web.Auth;

/// <summary>
/// H-079 : un projet hors périmètre (ou inexistant) répond 404 quel que soit le résultat des autres politiques, pour ne pas
/// révéler son existence ; les politiques de capacité ne donnent 403 que pour un projet visible.
/// </summary>
public sealed class ResultatAutorisationProjet : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaut = new();

    public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden && authorizeResult.AuthorizationFailure?.FailedRequirements.OfType<ProjetVisibleRequirement>().Any() == true)
        {
            // Levée vers GestionnaireExceptions : exactement le même ProblemDetails qu'un projet inexistant lu par un orchestrateur.
            throw new IntrouvableException("Projet introuvable.");
        }

        return _defaut.HandleAsync(next, context, policy, authorizeResult);
    }
}
