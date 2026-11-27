using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Common.Webhooks;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Infrastructure.Webhooks;
using Gprojet.Backend.Services.Planification.Evenements;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// API publique (P16-T05) sur pg-test : jetons d'accès personnels (valeur jamais stockée, révocation, expiration, portée, périmètre du propriétaire),
/// limitation de débit (429 + Retry-After) et webhooks sortants (SSRF, secret montré une fois, signature HMAC vérifiable par le destinataire).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ApiPubliqueApiTests(PgTestFixture pg)
{
    private readonly HorlogeFactice _horloge = new() { Maintenant = DateTimeOffset.UtcNow };

    private sealed record Contexte(string S, Guid Projet, Guid Autre, Guid Chef, Guid Hors);

    [Fact]
    public async Task Jeton_cree_une_fois_jamais_stocke_en_clair_et_donne_les_droits_de_son_proprietaire_sur_api_v1_seulement()
    {
        var x = await SemerAsync();
        await using var f = Fabrique();
        var session = Client(f, "dir" + x.S);

        var reponse = await session.PostAsJsonAsync("/api/jetons", new SaisieJetonDto("Intégration", PorteeJeton.Lecture, 30));
        reponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var cree = (await reponse.Content.ReadFromJsonAsync<JetonCreeDto>())!;
        cree.Valeur.Should().StartWith("gpt_").And.HaveLength(47);
        cree.Jeton.Prefixe.Should().Be(cree.Valeur[..12]);
        cree.Jeton.ExpireLe.Should().BeCloseTo(_horloge.Maintenant.AddDays(30), TimeSpan.FromSeconds(1));

        // Seule l'empreinte SHA-256 est en base : la valeur n'apparaît dans aucune colonne.
        var ligne = await Scalaire($"SELECT row_to_json(j)::text FROM commun.jeton_acces j WHERE id = '{cree.Jeton.Id}'");
        ligne.Should().NotContain(cree.Valeur).And.Contain(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(cree.Valeur))));
        (await (await session.GetAsync("/api/jetons")).Content.ReadAsStringAsync()).Should().NotContain(cree.Valeur).And.Contain(cree.Jeton.Prefixe);

        // Sur /api/v1, avec les droits du propriétaire (son projet visible) ; sur /api (hors version), le jeton n'est pas accepté.
        var api = Jeton(f, cree.Valeur);
        (await api.GetAsync($"/api/v1/projets/{x.Projet}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await api.GetAsync($"/api/projets/{x.Projet}")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Jeton(f, "gpt_" + new string('a', 43)).GetAsync($"/api/v1/projets/{x.Projet}")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Un jeton ne crée ni ne révoque de jeton (pas d'escalade durable).
        (await api.PostAsJsonAsync("/api/v1/jetons", new SaisieJetonDto("Fils", PorteeJeton.Lecture, 1))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Jeton_revoque_donne_401_et_jeton_expire_aussi()
    {
        var x = await SemerAsync();
        await using var f = Fabrique();
        var session = Client(f, "dir" + x.S);
        var revoque = await Creer(session, PorteeJeton.Ecriture, 30);
        var bientotExpire = await Creer(session, PorteeJeton.Ecriture, 1);
        var url = $"/api/v1/projets/{x.Projet}";

        (await Jeton(f, revoque.Valeur).GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Jeton(f, bientotExpire.Valeur).GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.OK);

        (await session.DeleteAsync($"/api/jetons/{revoque.Jeton.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Jeton(f, revoque.Valeur).GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await session.DeleteAsync($"/api/jetons/{revoque.Jeton.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent); // idempotent

        _horloge.Maintenant = _horloge.Maintenant.AddDays(2);
        (await Jeton(f, bientotExpire.Valeur).GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Le jeton d'un agent désactivé s'arrête aussitôt.
        var autre = await Creer(Client(f, "m1" + x.S), PorteeJeton.Lecture, 30);
        (await Jeton(f, autre.Valeur).GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.OK);
        await Executer($"UPDATE org.agent SET actif = false WHERE matricule = 'm1{x.S}'");
        (await Jeton(f, autre.Valeur).GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // On ne révoque pas le jeton d'autrui : 404.
        (await Client(f, "hors" + x.S).DeleteAsync($"/api/jetons/{bientotExpire.Jeton.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Portee_lecture_interdit_l_ecriture_et_le_jeton_reste_dans_le_perimetre_de_son_proprietaire()
    {
        var x = await SemerAsync();
        await using var f = Fabrique();
        var lecture = Jeton(f, (await Creer(Client(f, "dir" + x.S), PorteeJeton.Lecture, 30)).Valeur);
        var ecriture = Jeton(f, (await Creer(Client(f, "dir" + x.S), PorteeJeton.Ecriture, 30)).Valeur);
        var hors = Jeton(f, (await Creer(Client(f, "hors" + x.S), PorteeJeton.Ecriture, 30)).Valeur);
        var saisie = new SaisieWebhookDto("Chat", "https://hooks.exemple.ma/gp", [EvenementWebhook.TicketCree]);
        var url = $"/api/v1/projets/{x.Projet}/webhooks";

        (await lecture.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await lecture.PostAsJsonAsync(url, saisie)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ecriture.PostAsJsonAsync(url, saisie)).StatusCode.Should().Be(HttpStatusCode.Created);

        // Le propriétaire de ce jeton n'a pas ce projet dans son périmètre : 404, même en écriture.
        (await hors.GetAsync($"/api/v1/projets/{x.Projet}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await hors.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await hors.PostAsJsonAsync(url, saisie)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Depassement_du_debit_donne_429_avec_Retry_After_et_le_debit_est_compte_par_jeton()
    {
        var x = await SemerAsync();
        await using var f = Fabrique(null, ("ApiPublique:LimiteParMinute", "3"));
        var session = Client(f, "dir" + x.S);
        var a = Jeton(f, (await Creer(session, PorteeJeton.Lecture, 30)).Valeur);
        var b = Jeton(f, (await Creer(session, PorteeJeton.Lecture, 30)).Valeur);
        var url = $"/api/v1/projets/{x.Projet}";

        for (var i = 0; i < 3; i++)
        {
            (await a.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        var refus = await a.GetAsync(url);
        refus.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        refus.Headers.RetryAfter!.Delta!.Value.TotalSeconds.Should().BeInRange(1, 60);
        (await b.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.OK); // autre jeton, autre compteur
        // La limite ne vaut que pour /api/v1 : la session de l'agent sur /api n'est pas freinée.
        for (var i = 0; i < 5; i++)
        {
            (await session.GetAsync($"/api/projets/{x.Projet}")).StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }

    [Fact]
    public async Task Webhook_secret_montre_une_fois_destinations_internes_refusees_et_livraison_signee_verifiable_par_le_destinataire()
    {
        var x = await SemerAsync();
        var capture = new CaptureHandler();
        await using var f = Fabrique(s => s.AddSingleton<IEnvoiWebhook>(
            new EnvoiWebhook(new HttpClient(capture), _horloge, NullLogger<EnvoiWebhook>.Instance)));
        var chef = Client(f, "dir" + x.S);
        var url = $"/api/projets/{x.Projet}/webhooks";

        // Destinations refusées : réseau interne, loopback, métadonnées cloud, http, identifiants dans l'URL.
        foreach (var interdite in new[]
                 {
                     "https://localhost/x", "https://127.0.0.1/x", "https://10.0.0.5/x", "https://192.168.1.10/x", "https://169.254.169.254/latest/meta-data",
                     "https://[::1]/x", "https://serveur-interne/x", "http://hooks.exemple.ma/x", "https://u:p@hooks.exemple.ma/x",
                 })
        {
            (await chef.PostAsJsonAsync(url, new SaisieWebhookDto("Interdit", interdite, [EvenementWebhook.TicketCree]))).StatusCode
                .Should().Be(HttpStatusCode.BadRequest, interdite);
        }

        var reponse = await chef.PostAsJsonAsync(url, new SaisieWebhookDto("Chat", "https://hooks.exemple.ma/gp", [EvenementWebhook.TicketCree, EvenementWebhook.PhaseValidee]));
        reponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var cree = (await reponse.Content.ReadFromJsonAsync<WebhookCreeDto>())!;
        cree.Secret.Should().StartWith("whsec_");

        // Le secret n'est jamais renvoyé ensuite (liste, modification).
        (await (await chef.GetAsync(url)).Content.ReadAsStringAsync()).Should().NotContain(cree.Secret).And.NotContain("\"secret\"");
        var modifie = await chef.PutAsJsonAsync($"{url}/{cree.Webhook.Id}", new SaisieWebhookDto("Chat 2", "https://hooks.exemple.ma/gp2", [EvenementWebhook.TicketCree]));
        (await modifie.Content.ReadAsStringAsync()).Should().NotContain(cree.Secret);

        // Un événement du projet est livré, signé avec le secret reçu à la création ; celui d'un autre projet ne l'est pas ; un type non souscrit non plus.
        using (var scope = f.Services.CreateScope())
        {
            var publicateur = scope.ServiceProvider.GetRequiredService<IPublicateurEvenements>();
            await publicateur.PublierAsync(new TicketCree(Guid.NewGuid(), x.Autre, x.Chef));
            await publicateur.PublierAsync(new PhaseValidee(x.Projet, Guid.NewGuid(), 1, x.Chef)); // désabonné par la modification
            await publicateur.PublierAsync(new TicketCree(Guid.NewGuid(), x.Projet, x.Chef));
        }

        var envoi = await capture.AttendreAsync();
        envoi.Url.Should().Be("https://hooks.exemple.ma/gp2");
        envoi.Evenement.Should().Be("TICKET_CREE");
        SignatureWebhook.Verifier(cree.Secret, envoi.Signature, envoi.Corps, _horloge.Maintenant).Should().BeTrue();
        SignatureWebhook.Verifier(cree.Secret + "x", envoi.Signature, envoi.Corps, _horloge.Maintenant).Should().BeFalse();
        SignatureWebhook.Verifier(cree.Secret, envoi.Signature, envoi.Corps + " ", _horloge.Maintenant).Should().BeFalse();
        using var doc = JsonDocument.Parse(envoi.Corps);
        doc.RootElement.GetProperty("projetId").GetGuid().Should().Be(x.Projet);
        doc.RootElement.GetProperty("evenement").GetString().Should().Be("TICKET_CREE");
        await Task.Delay(300);
        capture.Recus.Should().HaveCount(1);

        // Droits : un simple membre ne gère pas les webhooks (403) ; un projet hors périmètre : 404.
        (await Client(f, "m1" + x.S).PostAsJsonAsync(url, new SaisieWebhookDto("Non", "https://hooks.exemple.ma/n", [EvenementWebhook.TicketCree]))).StatusCode
            .Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "hors" + x.S).GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.DeleteAsync($"{url}/{cree.Webhook.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await chef.GetFromJsonAsync<List<WebhookDto>>(url))!.Should().BeEmpty();
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public sealed record Recu(string Url, string Corps, string? Signature, string? Evenement);

        private readonly List<Recu> _recus = [];

        public IReadOnlyList<Recu> Recus { get { lock (_recus) { return [.. _recus]; } } }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage requete, CancellationToken ct)
        {
            var corps = await requete.Content!.ReadAsStringAsync(ct);
            lock (_recus)
            {
                _recus.Add(new(requete.RequestUri!.ToString(), corps,
                    requete.Headers.TryGetValues(SignatureWebhook.EnTete, out var s) ? s.Single() : null,
                    requete.Headers.TryGetValues("X-Gp-Event", out var e) ? e.Single() : null));
            }

            return new HttpResponseMessage(HttpStatusCode.OK);
        }

        public async Task<Recu> AttendreAsync()
        {
            for (var i = 0; i < 100 && Recus.Count == 0; i++)
            {
                await Task.Delay(50);
            }

            return Recus[0];
        }
    }

    private static async Task<JetonCreeDto> Creer(HttpClient session, PorteeJeton portee, int jours)
    {
        var r = await session.PostAsJsonAsync("/api/jetons", new SaisieJetonDto("Test", portee, jours));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<JetonCreeDto>())!;
    }

    private async Task<Contexte> SemerAsync()
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        static Guid N() => Guid.NewGuid();
        var (d1, d2, dir, m1, hors, type, projet, autre) = (N(), N(), N(), N(), N(), N(), N(), N());
        await Executer($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d1}', 'U1{s}', 'D1', 'DIRECTION', '{d1:N}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d2}', 'U2{s}', 'D2', 'DIRECTION', '{d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
              ('{dir}', 'dir{s}', 'Dir', 'P', 'dir{s}@x.ma', '{d1}'),
              ('{m1}', 'm1{s}', 'Un', 'P', 'm1{s}@x.ma', '{d1}'),
              ('{hors}', 'hors{s}', 'Hors', 'P', 'hors{s}@x.ma', '{d2}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir}' WHERE id = '{d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{hors}' WHERE id = '{d2}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'T{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite, chef_projet_id)
              VALUES ('{projet}', 'AP-{s}', 'Projet API', '{type}', '{dir}', '{d1}', '{d1:N}', '{dir}'),
                     ('{autre}', 'AQ-{s}', 'Autre projet', '{type}', '{dir}', '{d1}', '{d1:N}', '{dir}');
            INSERT INTO projet.membre_projet (projet_id, agent_id, role_projet) VALUES ('{projet}', '{dir}', 'CHEF_PROJET'), ('{projet}', '{m1}', 'MEMBRE');
            """);
        return new(s, projet, autre, dir, hors);
    }

    private async Task Executer(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private async Task<string> Scalaire(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (string)(await new NpgsqlCommand(sql, c).ExecuteScalarAsync())!;
    }

    private WebApplicationFactory<Program> Fabrique(Action<IServiceCollection>? configurer = null, params (string Cle, string Valeur)[] reglages) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
            foreach (var (cle, valeur) in reglages)
            {
                b.UseSetting(cle, valeur);
            }

            b.ConfigureServices(s =>
            {
                s.AddSingleton<IHorloge>(_horloge);
                configurer?.Invoke(s);
            });
        });

    private static HttpClient Client(WebApplicationFactory<Program> f, string matricule)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, matricule);
        return c;
    }

    private static HttpClient Jeton(WebApplicationFactory<Program> f, string valeur)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", valeur);
        return c;
    }
}
