using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Infrastructure;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Web.Auth;
using Gprojet.Backend.Web.Erreurs;
using Microsoft.AspNetCore.Authorization;

namespace Gprojet.Backend.Web;

public static class WebServiceCollectionExtensions
{
    /// <summary>
    /// Contrôleurs, erreurs en ProblemDetails, OpenAPI natif, politique PeutVoirProjet (périmètre, 404 prioritaire) et,
    /// en Development / Test, le chargeur d'identité de développement.
    /// </summary>
    public static IServiceCollection AddGpWeb(this IServiceCollection services, IHostEnvironment env)
    {
        if (InfrastructureServiceCollectionExtensions.AuthentificationDevAutorisee(env))
        {
            services.AddScoped<IChargeurIdentite, ChargeurIdentiteDev>();
        }

        services.AddScoped<IAuthorizationHandler, ProjetVisibleHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ResultatAutorisationProjet>();
        services.AddAuthorization(o => o.AddPolicy(RolesApplication.PolitiquePeutVoirProjet, p => p.AddRequirements(new ProjetVisibleRequirement())));

        services.AddControllers();
        services.AddProblemDetails();
        services.AddExceptionHandler<GestionnaireExceptions>();
        services.AddOpenApi();
        return services;
    }
}
