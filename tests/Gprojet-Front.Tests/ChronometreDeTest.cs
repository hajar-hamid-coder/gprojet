using Gprojet.Front.Api;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gprojet.Front.Tests;

/// <summary>Services du widget chronomètre du layout pour les tests qui rendent <c>MainLayout</c> : aucun chronomètre actif (204).</summary>
internal static class ChronometreDeTest
{
    private sealed class SansContenu : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.NoContent));
    }

    public static void AjouterChronometreVide(this IServiceCollection services)
    {
        services.AddLogging();
        services.TryAddSingleton<ChargementService>();
        services.TryAddSingleton<NotificationUiService>();
        services.TryAddSingleton<GestionnaireErreursUi>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(new TempsApiClient(new HttpClient(new SansContenu()) { BaseAddress = new Uri("http://localhost/") }));
        services.AddSingleton<ChronometreService>();
        services.AddSingleton<IFluxNotifications, FluxNotificationsDeTest>();
        services.AddSingleton(new NotificationsApiClient(new HttpClient(new CentreVide()) { BaseAddress = new Uri("http://localhost/") }));
        services.AddSingleton<NotificationsService>();
    }

    /// <summary>Centre de notifications vide : liste et compteur sans contenu.</summary>
    private sealed class CentreVide : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var json = r.RequestUri!.AbsolutePath.EndsWith("compteur", StringComparison.Ordinal)
                ? "{\"nonLues\":0}"
                : "{\"elements\":[],\"total\":0,\"page\":1,\"taille\":20}";
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") });
        }
    }
}
