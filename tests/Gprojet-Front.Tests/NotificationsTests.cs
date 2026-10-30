using System.Net;
using System.Text;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Front.Api;
using Gprojet.Front.Components;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Centre de notifications : compteur non lu (badge + région aria-live), push temps réel, lecture, états vide et erreur.</summary>
[Trait("Category", "Notifications")]
public sealed class NotificationsTests : BunitContext
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed class ServeurFactice : HttpMessageHandler
    {
        public List<NotificationDto> Serveur { get; } = [];

        public bool Panne { get; set; }

        public List<string> Appels { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var chemin = r.RequestUri!.AbsolutePath;
            Appels.Add($"{r.Method} {chemin}");
            if (Panne)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
            }

            object? corps = chemin switch
            {
                "/api/notifications/compteur" => new CompteurNotificationsDto(Serveur.Count(n => !n.EstLue)),
                "/api/notifications" => new PageDto<NotificationDto>(Serveur, Serveur.Count, 1, 20),
                "/api/notifications/preferences" when r.Method == HttpMethod.Get => new[] { new PreferenceNotificationDto("MENTION", true) },
                _ => null,
            };
            return Task.FromResult(corps is null
                ? new HttpResponseMessage(HttpStatusCode.NoContent)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(corps, Json), Encoding.UTF8, "application/json") });
        }
    }

    private readonly ServeurFactice _serveur = new();
    private readonly FluxNotificationsDeTest _flux = new();

    public NotificationsTests()
    {
        Services.AddLocalization();
        Services.AddLogging();
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("fr-MA");
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        Services.AddSingleton<IFluxNotifications>(_flux);
        Services.AddSingleton(new NotificationsApiClient(new HttpClient(_serveur) { BaseAddress = new Uri("http://localhost/") }));
        Services.AddSingleton<NotificationsService>();
    }

    private static NotificationDto Notif(string type = "MENTION", bool lue = false) =>
        new(Guid.NewGuid(), type, "Titre", "Détail", "/projets/x", lue, DateTimeOffset.UtcNow);

    private IRenderedComponent<CentreNotifications> Rendre() => Render<CentreNotifications>();

    [Fact]
    public void Le_compteur_non_lu_est_affiche_et_annonce_par_une_region_aria_live()
    {
        _serveur.Serveur.AddRange([Notif(), Notif(), Notif(lue: true)]);

        var cut = Rendre();

        cut.WaitForAssertion(() => cut.Find(".notif-badge").TextContent.Should().Be("2"));
        var region = cut.Find("[aria-live]");
        region.GetAttribute("aria-live").Should().Be("polite");
        region.TextContent.Should().Contain("2 notification(s) non lue(s)");
    }

    [Fact]
    public void Une_notification_poussee_incremente_le_compteur_sans_rechargement_puis_la_lire_le_decremente()
    {
        var cut = Rendre();
        cut.WaitForAssertion(() => cut.FindAll(".notif-badge").Should().BeEmpty());
        var avant = _serveur.Appels.Count;

        var poussee = Notif();
        cut.InvokeAsync(() => _flux.Pousser(poussee));

        cut.WaitForAssertion(() => cut.Find(".notif-badge").TextContent.Should().Be("1"));
        _serveur.Appels.Should().HaveCount(avant, "le message temps réel suffit, aucun appel REST");

        cut.Find("button[aria-controls='panneau-notifications']").Click();
        cut.FindAll(".notif-item.non-lue").Should().ContainSingle();
        cut.Find(".notif-item a").Click();
        cut.WaitForAssertion(() => cut.FindAll(".notif-badge").Should().BeEmpty());
        _serveur.Appels.Should().Contain($"POST /api/notifications/{poussee.Id}/lue");
    }

    [Fact]
    public void Tout_marquer_comme_lu_remet_le_compteur_a_zero()
    {
        _serveur.Serveur.AddRange([Notif(), Notif()]);
        var cut = Rendre();
        cut.WaitForAssertion(() => cut.Find(".notif-badge").TextContent.Should().Be("2"));

        cut.Find("button[aria-controls='panneau-notifications']").Click();
        cut.Find("button[aria-label='Tout marquer comme lu']").Click();

        cut.WaitForAssertion(() => cut.FindAll(".notif-badge").Should().BeEmpty());
        cut.FindAll(".notif-item.non-lue").Should().BeEmpty();
        cut.Find("[aria-live]").TextContent.Should().Contain("Aucune notification non lue");
    }

    [Fact]
    public void Etat_vide_et_etat_erreur_sont_distincts()
    {
        var cut = Rendre();
        cut.WaitForAssertion(() => cut.FindAll(".notif-badge").Should().BeEmpty());
        cut.Find("button[aria-controls='panneau-notifications']").Click();
        cut.Find(".notif-etat").TextContent.Should().Contain("aucune notification");

        _serveur.Panne = true;
        cut.InvokeAsync(() => _flux.SimulerReconnexion());
        cut.WaitForAssertion(() => cut.Find(".notif-etat[role='alert']").TextContent.Should().Contain("Impossible de charger"));
    }

    [Fact]
    public void Les_preferences_listent_les_types_et_se_modifient()
    {
        var cut = Rendre();
        cut.Find("button[aria-controls='panneau-notifications']").Click();
        cut.Find("button[aria-label='Préférences de notification']").Click();

        cut.WaitForAssertion(() => cut.FindAll(".notif-pref input[type=checkbox]").Should().ContainSingle());
        cut.Find(".notif-pref input").Change(false);

        cut.WaitForAssertion(() => _serveur.Appels.Should().Contain("PUT /api/notifications/preferences/MENTION"));
    }
}
