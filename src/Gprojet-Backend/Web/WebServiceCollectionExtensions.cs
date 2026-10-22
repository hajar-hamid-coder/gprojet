using Gprojet.Backend.Infrastructure;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Web.Auth;
using Gprojet.Backend.Web.Erreurs;

namespace Gprojet.Backend.Web;

public static class WebServiceCollectionExtensions
{
    /// <summary>Contrôleurs, erreurs en ProblemDetails, OpenAPI natif et, en Development / Test, le chargeur d'identité de développement.</summary>
    public static IServiceCollection AddGpWeb(this IServiceCollection services, IHostEnvironment env)
    {
        if (InfrastructureServiceCollectionExtensions.AuthentificationDevAutorisee(env))
        {
            services.AddScoped<IChargeurIdentite, ChargeurIdentiteDev>();
        }

        services.AddControllers();
        services.AddProblemDetails();
        services.AddExceptionHandler<GestionnaireExceptions>();
        services.AddOpenApi();
        return services;
    }
}
