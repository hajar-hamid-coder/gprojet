using Gprojet.Backend.Orchestration.Cadrage;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Infrastructure;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Web.Auth;
using Gprojet.Backend.Orchestration.Commun;
using Gprojet.Backend.Web.Erreurs;
using Gprojet.Backend.Web.Hubs;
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
        // Claims d'un agent à partir de son matricule : schéma « Dev », login BFF de développement et jetons d'accès personnels (tous environnements).
        services.AddScoped<IChargeurIdentite, ChargeurIdentiteDev>();
        services.AddScoped<IAuthentificateurJeton, AuthentificateurJeton>();
        services.AddGpApiPublique();

        services.AddScoped<IAuthorizationHandler, ProjetVisibleHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ResultatAutorisationProjet>();
        services.AddAuthorization(o => o.AddPolicy(RolesApplication.PolitiquePeutVoirProjet, p => p.AddRequirements(new ProjetVisibleRequirement())));

        services.AddSignalR();
        services.AddSingleton<INotificationDiffuseur, NotificationDiffuseurSignalR>();
        services.AddSingleton<ICadrageDiffuseur, CadrageDiffuseurSignalR>();
        services.AddControllers();
        services.AddProblemDetails();
        services.AddExceptionHandler<GestionnaireExceptions>();
        services.AddOpenApi();
        return services;
    }
}
