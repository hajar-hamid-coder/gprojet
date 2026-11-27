using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Infrastructure.Courriel;
using Gprojet.Backend.Infrastructure.Deploiement;
using Microsoft.Extensions.Options;
using Gprojet.Backend.Infrastructure.Evenements;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Infrastructure.Generation;
using Gprojet.Backend.Infrastructure.Gitlab;
using Gprojet.Backend.Infrastructure.Qualite;
using Gprojet.Backend.Common.Qualite;
using Gprojet.Backend.Infrastructure.Stockage;
using Gprojet.Backend.Infrastructure.Webhooks;
using Gprojet.Backend.Common.Webhooks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Gprojet.Backend.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>Environnements où le schéma d'authentification « Dev » (en-tête X-Dev-Matricule) et le login BFF de développement existent.</summary>
    public static bool AuthentificationDevAutorisee(IHostEnvironment env) => env.IsDevelopment() || env.IsEnvironment("Test");

    public static IServiceCollection AddGpInfrastructure(this IServiceCollection services, IHostEnvironment env)
    {
        services.AddSingleton<IEnvoiCourriel, EnvoiCourriel>();
        services.AddSingleton<IHorloge, HorlogeSysteme>();
        services.AddOptions<PiecesJointesOptions>().BindConfiguration("PiecesJointes");
        services.AddSingleton<IStockageFichiers, StockageDisque>();
        services.AddOptions<GenerationOptions>().BindConfiguration("Generation");
        services.AddSingleton<IEspacesGeneration, EspacesGenerationDisque>();
        services.AddSingleton<IAnalyseurFichier, AnalyseurAucunControle>(); // H-008 : ClamAV remplace cette implémentation neutre
        services.AddOptions<GitlabOptions>().BindConfiguration("Gitlab");
        services.AddHttpClient<IClientGitlab, ClientGitlab>();
        services.AddOptions<SonarOptions>().BindConfiguration("Sonar");
        services.AddHttpClient<IClientSonarQube, ClientSonarQube>();
        services.AddOptions<DeploiementOptions>().BindConfiguration("Deploiement");
        services.AddHttpClient<ISondeSante, SondeSante>()
            .ConfigurePrimaryHttpMessageHandler(sp => SondeSante.CreerHandler(sp.GetRequiredService<IOptions<DeploiementOptions>>().Value));
        services.AddScoped<ContexteRequete>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, UtilisateurCourant>();
        services.AddScoped<IPublicateurEvenements, PublicateurEvenements>(); // consommateurs (P9) : AddScoped<IGestionnaireEvenement, ...>()

        // shortcut: authentification de développement seule ; Keycloak (OIDC) la remplace en P18. Ailleurs : « Refus » = 401 systématique.
        // Dev/Test : schéma « Gp » = en-tête X-Dev-Matricule s'il est présent (tests, outils), sinon cookie de session (login BFF).
        // Partout : « Authorization: Bearer gpt_… » = jeton d'accès personnel (API publique /api/v1, voir JetonAuthHandler).
        // IChargeurIdentite et IAuthentificateurJeton : implémentés et enregistrés par AddGpWeb (Web/Auth), l'Infrastructure ne dépend ni des Services ni de l'Orchestration.
        var dev = AuthentificationDevAutorisee(env);
        var authentification = services.AddAuthentication(CookieSession.SchemaCombine)
            .AddPolicyScheme(CookieSession.SchemaCombine, null, o => o.ForwardDefaultSelector = ctx =>
                JetonAuthHandler.PresenteUnJeton(ctx.Request) ? JetonAuthHandler.Schema
                : !dev ? SchemaRefus.Schema
                : ctx.Request.Headers.ContainsKey(DevAuthHandler.EnTete) ? DevAuthHandler.Schema : CookieAuthenticationDefaults.AuthenticationScheme)
            .AddScheme<AuthenticationSchemeOptions, JetonAuthHandler>(JetonAuthHandler.Schema, null);
        if (dev)
        {
            authentification
                .AddScheme<AuthenticationSchemeOptions, DevAuthHandler>(DevAuthHandler.Schema, null)
                .AddCookie(o =>
                {
                    o.Cookie.Name = CookieSession.Nom;
                    o.Cookie.HttpOnly = true;
                    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    o.Cookie.SameSite = SameSiteMode.Strict;
                    o.ExpireTimeSpan = TimeSpan.FromHours(8);
                    o.SlidingExpiration = true;
                    // SPA : pas de redirection vers une page de login, l'API répond 401 / 403.
                    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
                    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
                });
        }
        else
        {
            authentification.AddScheme<AuthenticationSchemeOptions, SchemaRefus>(SchemaRefus.Schema, null);
        }

        services.AddSingleton<FileWebhooks>();
        services.AddSingleton<IFileWebhooks>(sp => sp.GetRequiredService<FileWebhooks>());
        services.AddHostedService<DiffuseurWebhooks>();
        services.AddHttpClient<IEnvoiWebhook, EnvoiWebhook>(c => c.Timeout = EnvoiWebhook.Delai)
            .ConfigurePrimaryHttpMessageHandler(EnvoiWebhook.CreerHandler);

        // Rôles hiérarchiques lus au login (claims, H-032) ; la visibilité des données passe toujours par IPerimetreCourant.
        services.AddAuthorization(o =>
        {
            o.AddPolicy(RolesApplication.PolitiqueEstChef,
                p => p.RequireRole(RolesApplication.Directeur, RolesApplication.ChefDivision, RolesApplication.ChefService));
            o.AddPolicy(RolesApplication.PolitiqueEstChefDivision, p => p.RequireRole(RolesApplication.Directeur, RolesApplication.ChefDivision));
            o.AddPolicy(RolesApplication.PolitiqueEstDirecteur, p => p.RequireRole(RolesApplication.Directeur));
            o.AddPolicy(RolesApplication.PolitiquePortefeuilleDirection, p => p.RequireRole(RolesApplication.Directeur));
            o.AddPolicy(RolesApplication.PolitiqueTableauDivision, p => p.RequireRole(RolesApplication.ChefDivision));
            o.AddPolicy(RolesApplication.PolitiqueTableauService, p => p.RequireRole(RolesApplication.ChefService));
            o.AddPolicy(RolesApplication.PolitiqueTableauAgent, p => p.RequireRole(RolesApplication.Agent));
            o.AddPolicy(RolesApplication.PolitiqueSansJeton, p => p.RequireAssertion(c => !c.User.HasClaim(x => x.Type == JetonAuthHandler.ClaimJeton)));
            o.AddPolicy(RolesApplication.PolitiqueAdministration, p => p.RequireRole(RolesApplication.Directeur, RolesApplication.ResponsableEntite));

            // Gardes grossières des projets (P5-T06, H-079) : le contrôle fin (quelle entité, quel projet) reste dans les services.
            o.AddPolicy(RolesApplication.PolitiquePeutCreerProjet, p => p.RequireRole(RolesApplication.DroitCreerProjet));
            o.AddPolicy(RolesApplication.PolitiquePeutAffecterDivision, p => p.RequireRole(RolesApplication.DroitAffecterDivision));
            o.AddPolicy(RolesApplication.PolitiquePeutAffecterService, p => p.RequireRole(RolesApplication.DroitAffecterService));
            o.AddPolicy(RolesApplication.PolitiquePeutGererEquipe, p => p.RequireRole(RolesApplication.DroitGererEquipe));
            o.AddPolicy(RolesApplication.PolitiquePeutAffecter,
                p => p.RequireRole(RolesApplication.DroitAffecterDivision, RolesApplication.DroitAffecterService));
            o.AddPolicy(RolesApplication.PolitiquePeutRepondreAffectation,
                p => p.RequireRole(RolesApplication.DroitAffecterService, RolesApplication.DroitGererEquipe));
        });
        return services;
    }
}
