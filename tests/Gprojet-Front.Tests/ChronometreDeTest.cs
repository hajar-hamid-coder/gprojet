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
    }
}
