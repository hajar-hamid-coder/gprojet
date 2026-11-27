using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Gprojet.Backend.Web.Auth;

/// <summary>Section de configuration « ApiPublique » : plafond de requêtes par minute et par jeton (par agent sans jeton, par adresse IP sans identité) sur <c>/api/v1</c>.</summary>
public sealed class ApiPubliqueOptions
{
    public int LimiteParMinute { get; set; } = 120;
}

/// <summary>
/// API publique versionnée : <c>/api/v1/…</c> est l'alias de <c>/api/…</c> (mêmes contrôleurs, mêmes politiques, même périmètre : un jeton n'ouvre
/// aucune porte de plus que son propriétaire). Sur ce préfixe seulement : jetons d'accès acceptés, portée appliquée, limitation de débit.
/// </summary>
public static class ApiPublique
{
    private static readonly PathString Prefixe = new("/api/v1");

    public static IServiceCollection AddGpApiPublique(this IServiceCollection services)
    {
        services.AddOptions<ApiPubliqueOptions>().BindConfiguration("ApiPublique");
        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<ApiPubliqueOptions>>((o, api) =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = (ctx, _) =>
            {
                if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var attente))
                {
                    ctx.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(attente.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                return ValueTask.CompletedTask;
            };
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
            {
                if (!ctx.Items.ContainsKey(JetonAuthHandler.CleApiV1))
                {
                    return RateLimitPartition.GetNoLimiter("hors-v1");
                }

                // Un refus d'authentification (jeton révoqué, deviné…) compte contre l'adresse : pas de force brute gratuite.
                var user = ctx.User;
                var cle = user.FindFirstValue(JetonAuthHandler.ClaimJeton) is { } jeton ? "jeton:" + jeton
                    : user.Identity?.IsAuthenticated == true ? "agent:" + user.FindFirstValue(ClaimTypes.NameIdentifier)
                    : "ip:" + ctx.Connection.RemoteIpAddress;
                return RateLimitPartition.GetFixedWindowLimiter(cle, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = Math.Max(1, api.Value.LimiteParMinute),
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                });
            });
        });
        return services;
    }

    /// <summary>Réécrit <c>/api/v1/x</c> en <c>/api/x</c> (avant le routage) et marque la requête.</summary>
    public static IApplicationBuilder UseApiV1(this IApplicationBuilder app) => app.Use((ctx, next) =>
    {
        if (ctx.Request.Path.StartsWithSegments(Prefixe, out var reste))
        {
            ctx.Items[JetonAuthHandler.CleApiV1] = true;
            ctx.Request.Path = new PathString("/api").Add(reste);
        }

        return next();
    });

    /// <summary>Un jeton de portée lecture ne fait que GET / HEAD / OPTIONS : toute autre méthode répond 403. À placer après l'authentification.</summary>
    public static IApplicationBuilder UsePorteeJeton(this IApplicationBuilder app) => app.Use((ctx, next) =>
    {
        var r = ctx.Request;
        var lecture = HttpMethods.IsGet(r.Method) || HttpMethods.IsHead(r.Method) || HttpMethods.IsOptions(r.Method);
        if (!lecture && ctx.User.FindFirstValue(JetonAuthHandler.ClaimPortee) == PorteeJeton.Lecture.ToString())
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        return next();
    });
}
