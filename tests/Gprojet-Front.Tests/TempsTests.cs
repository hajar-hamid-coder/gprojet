using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Front.Api;
using Gprojet.Front.Components;
using Gprojet.Front.Pages.Temps;
using Gprojet.Front.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Gprojet.Front.Tests;

/// <summary>Feuille de temps hebdomadaire, file de validation et widget chronomètre (P7-T07, H-124).</summary>
[Trait("Category", "Temps")]
public sealed class TempsTests : BunitContext
{
    private sealed class Simule(Func<HttpRequestMessage, string?, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            f(r, r.Content is null ? null : await r.Content.ReadAsStringAsync(ct));
    }

    private sealed class HorlogeFixe(DateTimeOffset maintenant) : TimeProvider
    {
        public DateTimeOffset Maintenant { get; set; } = maintenant;
        public override DateTimeOffset GetUtcNow() => Maintenant;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly DateOnly Lundi = new(2026, 3, 2);
    private static readonly Guid Hors = Guid.NewGuid();
    private static readonly Guid Projet = Guid.NewGuid();
    private static readonly Guid FeuilleId = Guid.NewGuid();

    private readonly HorlogeFixe _horloge = new(new DateTimeOffset(2026, 3, 4, 10, 0, 0, TimeSpan.Zero));
    private readonly List<(HttpMethod Methode, string Url, string? Corps)> _requetes = [];
    private FeuilleTempsDto _feuille;
    private HttpStatusCode _validations = HttpStatusCode.OK;
    private HttpStatusCode _consolidation = HttpStatusCode.OK;
    private ChronometreDto? _chrono;
    private List<FeuilleAValiderDto> _file = [];

    public TempsTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-MA");
        _feuille = Feuille(StatutDeFeuilleTemps.Brouillon, Saisie(Lundi, 20m));
        Services.AddLocalization();
        Services.AddLogging();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(_horloge);
        Services.AddSingleton<ChargementService>();
        Services.AddSingleton<NotificationUiService>();
        Services.AddSingleton<GestionnaireErreursUi>();
        HttpClient Client() => new(new Simule(Repondre)) { BaseAddress = new Uri("http://localhost/") };
        Services.AddSingleton(new TempsApiClient(Client()));
        Services.AddSingleton(new PlanificationApiClient(Client()));
        Services.AddSingleton<TempsService>();
        Services.AddSingleton<ChronometreService>();
    }

    private static SaisieTempsDto Saisie(DateOnly jour, decimal h) => new(Guid.NewGuid(), FeuilleId, jour, h, Hors, null, null, null, null, 3);

    private static FeuilleTempsDto Feuille(StatutDeFeuilleTemps statut, params SaisieTempsDto[] saisies) =>
        new(FeuilleId, Lundi, statut, statut == StatutDeFeuilleTemps.Rejetee ? "Trop vague" : null, saisies);

    private static HttpResponseMessage Json<T>(T v) => new(HttpStatusCode.OK) { Content = JsonContent.Create(v, options: Web) };

    private HttpResponseMessage Repondre(HttpRequestMessage r, string? corps)
    {
        var chemin = r.RequestUri!.AbsolutePath;
        _requetes.Add((r.Method, chemin, corps));
        return chemin switch
        {
            "/api/temps/feuilles/2026-03-02" => Json(_feuille),
            "/api/temps/categories-activite" => Json(new[]
            {
                new CategorieActiviteDto(Hors, "FORM", "Formation", false, true, 1),
                new CategorieActiviteDto(Projet, "PROJ", "Projet", true, true, 1),
            }),
            "/api/moi/tickets" => Json(Array.Empty<object>()),
            "/api/temps/validations" => _validations == HttpStatusCode.OK ? Json(_file) : new HttpResponseMessage(_validations),
            "/api/temps/consolidation" => _consolidation == HttpStatusCode.OK ? Json(Array.Empty<LigneConsolidationTempsDto>()) : new HttpResponseMessage(_consolidation),
            "/api/temps/chronometre" when r.Method == HttpMethod.Get => _chrono is null ? new HttpResponseMessage(HttpStatusCode.NoContent) : Json(_chrono),
            "/api/temps/chronometre" => Json(_chrono = new ChronometreDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Projet, _horloge.Maintenant)),
            "/api/temps/chronometre/arreter" => Json(Saisie(new DateOnly(2026, 3, 4), 1.5m)),
            _ when chemin.EndsWith("/decision", StringComparison.Ordinal) => new HttpResponseMessage(HttpStatusCode.NoContent),
            _ when chemin.StartsWith("/api/temps/validations/", StringComparison.Ordinal) => Json(Feuille(StatutDeFeuilleTemps.Soumise, Saisie(Lundi, 7m))),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    private IRenderedComponent<FeuilleTemps> RendreFeuille()
    {
        var cut = Render<FeuilleTemps>();
        cut.WaitForState(() => cut.FindAll(".grille-temps").Count == 1);
        return cut;
    }

    private static void Ajouter(IRenderedComponent<FeuilleTemps> cut) =>
        cut.FindAll("button").Single(b => b.TextContent.Trim() == "Ajouter une saisie").Click();

    // ---- Grille hebdomadaire ----

    [Fact]
    public void La_grille_affiche_les_totaux_du_jour_et_de_la_semaine()
    {
        var cut = RendreFeuille();

        cut.Find("tfoot").TextContent.Should().Contain("20 h");
        cut.Find("caption").TextContent.Should().Contain("Saisies de la semaine");
        cut.FindAll("thead th[scope=col]").Should().HaveCount(9); // activité + 7 jours + total
        cut.Find("[role=status].sr-only").TextContent.Should().Contain("Total de la semaine");
    }

    [Fact]
    public void Un_total_journalier_superieur_a_24_h_est_signale_avant_tout_envoi()
    {
        var cut = RendreFeuille();
        Ajouter(cut);
        cut.Find("#tp-jour").Change("0");
        cut.Find("#tp-duree").Change("5");

        cut.Find("form").Submit();

        cut.Find("[role=dialog] [role=alert]").TextContent.Should().Contain("24 h");
        _requetes.Should().NotContain(r => r.Methode != HttpMethod.Get, "aucun POST / PUT ne part");
    }

    [Fact]
    public void Une_saisie_valide_est_envoyee_au_serveur()
    {
        var cut = RendreFeuille();
        Ajouter(cut);
        cut.Find("#tp-jour").Change("1");
        cut.Find("#tp-duree").Change("2");

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => _requetes.Should().ContainSingle(r => r.Methode == HttpMethod.Post && r.Url == "/api/temps/saisies"));
        _requetes.Single(r => r.Methode == HttpMethod.Post).Corps.Should().Contain("2026-03-03").And.Contain("\"dureeH\":2");
    }

    [Fact]
    public void Une_erreur_du_serveur_est_affichee_dans_le_dialogue()
    {
        var cut = RendreFeuille();
        Ajouter(cut);
        cut.Find("#tp-jour").Change("2");
        // Catégorie de projet sans cible : refusé côté client, sans appel.
        cut.Find("#tp-categorie").Change(Projet.ToString());

        cut.Find("form").Submit();

        cut.Find("[role=dialog] [role=alert]").TextContent.Should().Contain("tâche ou le ticket");
        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Post);
    }

    [Fact]
    public void Une_feuille_soumise_est_en_lecture_seule()
    {
        _feuille = Feuille(StatutDeFeuilleTemps.Soumise, Saisie(Lundi, 8m));

        var cut = RendreFeuille();

        cut.FindAll("button.saisie-valeur").Should().BeEmpty();
        cut.FindAll("button.toolbar-btn.primary").Should().BeEmpty("ni ajout ni soumission");
        cut.Markup.Should().Contain("plus modifiable");
    }

    [Fact]
    public void Une_feuille_rejetee_est_modifiable_et_affiche_le_motif()
    {
        _feuille = Feuille(StatutDeFeuilleTemps.Rejetee, Saisie(Lundi, 8m));

        var cut = RendreFeuille();

        cut.Find(".message-erreur").TextContent.Should().Contain("Trop vague");
        cut.FindAll("button.saisie-valeur").Should().HaveCount(1);
    }

    [Fact]
    public void La_navigation_charge_la_semaine_suivante()
    {
        var cut = RendreFeuille();

        cut.Find("button[aria-label='Semaine suivante']").Click();

        cut.WaitForAssertion(() => _requetes.Should().Contain(r => r.Url == "/api/temps/feuilles/2026-03-09"));
    }

    // ---- File de validation ----

    private IRenderedComponent<ValidationTemps> RendreValidation(string? attendu = null)
    {
        var cut = Render<ValidationTemps>();
        cut.WaitForState(() => attendu is null ? cut.FindAll(".fiche-attente").Count == 0 : cut.Markup.Contains(attendu, StringComparison.Ordinal));
        return cut;
    }

    [Fact]
    public void La_file_n_affiche_que_les_feuilles_renvoyees_par_l_api_du_perimetre()
    {
        _file = [new(FeuilleId, Guid.NewGuid(), "Amina Benali", Lundi, _horloge.Maintenant, null, 38m)];

        var cut = RendreValidation("Amina Benali");

        cut.FindAll("tbody tr[data-agent]").Should().ContainSingle().Which.GetAttribute("data-agent").Should().Be("Amina Benali");
    }

    [Fact]
    public void La_file_vide_affiche_un_etat_vide()
    {
        var cut = RendreValidation("Aucune feuille en attente");

        cut.FindAll("tbody tr[data-agent]").Should().BeEmpty();
    }

    [Fact]
    public void Un_403_est_gere_proprement_sans_planter()
    {
        _validations = HttpStatusCode.Forbidden;

        var cut = RendreValidation("pas accès");

        cut.Find("[role=alert]").TextContent.Should().Contain("pas accès");
    }

    [Fact]
    public void Le_verrouillage_n_est_propose_que_si_l_api_autorise_la_consolidation()
    {
        _consolidation = HttpStatusCode.Forbidden;
        RendreValidation("Aucune feuille en attente").FindAll("#tv-periode").Should().BeEmpty();

        _consolidation = HttpStatusCode.OK;
        var cut = RendreValidation("Verrouiller la période");

        cut.FindAll("#tv-periode").Should().ContainSingle();
    }

    [Fact]
    public void Un_rejet_sans_motif_est_bloque_cote_client()
    {
        _file = [new(FeuilleId, Guid.NewGuid(), "Amina Benali", Lundi, _horloge.Maintenant, null, 7m)];
        var cut = RendreValidation("Amina Benali");
        cut.Find("button[aria-label^='Examiner']").Click();
        cut.WaitForState(() => cut.FindAll("#tv-motif").Count == 1);

        cut.FindAll("button").Single(b => b.TextContent.Trim() == "Rejeter").Click();

        cut.Find("[role=alert]").TextContent.Should().Contain("motivé");
        _requetes.Should().NotContain(r => r.Methode == HttpMethod.Post, "aucun appel de décision");
    }

    [Fact]
    public void Un_rejet_motive_envoie_la_decision()
    {
        _file = [new(FeuilleId, Guid.NewGuid(), "Amina Benali", Lundi, _horloge.Maintenant, null, 7m)];
        var cut = RendreValidation("Amina Benali");
        cut.Find("button[aria-label^='Examiner']").Click();
        cut.WaitForState(() => cut.FindAll("#tv-motif").Count == 1);
        cut.Find("#tv-motif").Input("Motif libre");

        cut.FindAll("button").Single(b => b.TextContent.Trim() == "Rejeter").Click();

        cut.WaitForAssertion(() => _requetes.Should().ContainSingle(r => r.Methode == HttpMethod.Post && r.Url.EndsWith("/decision", StringComparison.Ordinal)));
        _requetes.Single(r => r.Methode == HttpMethod.Post).Corps.Should().Contain("\"valider\":false").And.Contain("Motif libre");
    }

    // ---- Widget chronomètre ----

    [Fact]
    public async Task Le_widget_demarre_affiche_le_temps_ecoule_puis_arrete_en_montrant_la_saisie_creee()
    {
        var cut = Render<BarreChronometre>();
        cut.FindAll(".chrono-temps").Should().BeEmpty("aucun chronomètre actif au départ");

        await cut.InvokeAsync(() => Services.GetRequiredService<ChronometreService>().DemarrerAsync(Guid.NewGuid()));
        _horloge.Maintenant = _horloge.Maintenant.AddSeconds(95);
        cut.Render();

        cut.Find(".chrono-temps").TextContent.Should().Contain("00:01:35");
        cut.Find("[role=status].sr-only").TextContent.Should().Contain("démarré");

        cut.Find("button[aria-label='Arrêter le chronomètre']").Click();

        cut.WaitForAssertion(() => cut.Find(".chrono-resultat").TextContent.Should().Contain("Saisie créée").And.Contain("1,5"));
        cut.FindAll(".chrono-temps").Should().BeEmpty();
        _requetes.Should().Contain(r => r.Methode == HttpMethod.Post && r.Url == "/api/temps/chronometre/arreter");
    }

    [Fact]
    public void Le_widget_reprend_un_chronometre_deja_actif()
    {
        _chrono = new ChronometreDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Projet, _horloge.Maintenant.AddHours(-2));

        var cut = Render<BarreChronometre>();

        cut.WaitForAssertion(() => cut.Find(".chrono-temps").TextContent.Should().Contain("02:00:00"));
    }
}
