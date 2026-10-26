using Gprojet.Backend.Orchestration.Projets;
using Microsoft.AspNetCore.Authorization;

namespace Gprojet.Backend.Web.Auth;

/// <summary>Évalue <see cref="ProjetVisibleRequirement"/> par le périmètre courant (<see cref="ProjetOrchestrator.EstVisibleAsync"/>).</summary>
public sealed class ProjetVisibleHandler(ProjetOrchestrator projets) : AuthorizationHandler<ProjetVisibleRequirement, HttpContext>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ProjetVisibleRequirement requirement, HttpContext resource)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return; // anonyme : 401 par DenyAnonymous, sans interroger le périmètre
        }

        var valeur = resource.GetRouteValue(ProjetVisibleRequirement.ValeurDeRoute);
        if (valeur is null
            || (Guid.TryParse(valeur.ToString(), out var id) && await projets.EstVisibleAsync(id, resource.RequestAborted)))
        {
            context.Succeed(requirement);
        }
    }
}
