using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Services.Projets.Evenements;
using Gprojet.Backend.Orchestration.Commun;
using Gprojet.Backend.Web.Hubs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Notifications temps réel sur pg-test (P9-T03). D1 (dir) → V1 (chefV), V2 (chefV2). Une affectation du directeur vers V1 doit arriver
/// par SignalR au seul chefV (jamais à chefV2), puis être lue / comptée / réglée par l'API ; résumé quotidien en .eml.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class NotificationsApiTests(PgTestFixture pg)
{
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];

    private Guid Id(string cle) => _ids.TryGetValue(cle, out var id) ? id : _ids[cle] = Guid.CreateVersion7();

    private string Mat(string agent) => agent + _sfx;

    private async Task SemerAsync()
    {
        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, N("D1"), "dir"),
            ("V1", "DIVISION", "D1", $"{N("D1")}.{N("V1")}", "chefV"),
            ("V2", "DIVISION", "D1", $"{N("D1")}.{N("V2")}", "chefV2"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        sql += string.Concat(entites.Select(e =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{Id(e.Chef)}', '{Mat(e.Chef)}', 'N', 'P', '{e.Chef}{_sfx}@x.ma', '{Id(e.Cle)}');\n" +
            $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private WebApplicationFactory<Program> Fabrique(string? dossierEml = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
            if (dossierEml is not null)
            {
                b.UseSetting("Courriel:DossierEml", dossierEml);
            }
        });

    private HttpClient Client(WebApplicationFactory<Program> f, string agent)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private async Task<(HubConnection Connexion, List<NotificationDto> Recues)> ConnecterAsync(WebApplicationFactory<Program> f, string agent)
    {
        var recues = new List<NotificationDto>();
        var connexion = new HubConnectionBuilder()
            .WithUrl(new Uri(f.Server.BaseAddress, NotificationsHub.Chemin), o =>
            {
                o.HttpMessageHandlerFactory = _ => f.Server.CreateHandler();
                o.Transports = HttpTransportType.LongPolling; // le serveur de test n'ouvre pas de WebSocket
                o.Headers.Add(DevAuthHandler.EnTete, Mat(agent));
            })
            .Build();
        connexion.On<NotificationDto>(NotificationsHub.MethodeClient, n => { lock (recues) { recues.Add(n); } });
        await connexion.StartAsync();
        return (connexion, recues);
    }

    private static async Task<bool> AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
        {
            await Task.Delay(50);
        }

        return condition();
    }

    private async Task<Guid> AffecterAVAsync(WebApplicationFactory<Program> f)
    {
        var dev = Guid.Parse((await ScalarAsync("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime"))!);
        var cree = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet notifié", dev));
        cree.StatusCode.Should().Be(HttpStatusCode.Created, await cree.Content.ReadAsStringAsync());
        var projet = (await cree.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        var r = await Client(f, "dir").PostAsJsonAsync($"/api/projets/{projet}/affectations", new AffecterProjetDto(Id("V1")));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return projet;
    }

    private async Task<string?> ScalarAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (await new NpgsqlCommand(sql, c).ExecuteScalarAsync())?.ToString();
    }

    [Fact]
    public async Task Une_affectation_n_atteint_par_SignalR_que_le_chef_cible_puis_se_lit_et_se_compte_par_l_API()
    {
        await SemerAsync();
        using var f = Fabrique();
        var (cibleCx, cibleRecues) = await ConnecterAsync(f, "chefV");
        var (autreCx, autreRecues) = await ConnecterAsync(f, "chefV2");
        try
        {
            await AffecterAVAsync(f);

            (await AttendreAsync(() => { lock (cibleRecues) { return cibleRecues.Count == 1; } })).Should().BeTrue("le chef ciblé reçoit la notification");
            NotificationDto recue;
            lock (cibleRecues) { recue = cibleRecues[0]; }
            recue.Type.Should().Be("AFFECTATION_RECUE");
            recue.EstLue.Should().BeFalse();
            recue.Titre.Should().NotContain("Projet notifié", "aucun intitulé de projet dans le contenu");

            await Task.Delay(300);
            lock (autreRecues) { autreRecues.Should().BeEmpty("un autre chef ne reçoit rien"); }

            var chefV = Client(f, "chefV");
            var chefV2 = Client(f, "chefV2");
            (await chefV.GetFromJsonAsync<CompteurNotificationsDto>("/api/notifications/compteur"))!.NonLues.Should().Be(1);
            (await chefV2.GetFromJsonAsync<CompteurNotificationsDto>("/api/notifications/compteur"))!.NonLues.Should().Be(0);
            (await chefV2.GetFromJsonAsync<PageDto<NotificationDto>>("/api/notifications"))!.Elements.Should().BeEmpty();
            (await chefV.GetFromJsonAsync<PageDto<NotificationDto>>("/api/notifications?nonLuesSeulement=true"))!.Elements.Should().ContainSingle(n => n.Id == recue.Id);

            (await chefV2.PostAsync($"/api/notifications/{recue.Id}/lue", null)).StatusCode.Should().Be(HttpStatusCode.NotFound, "la notification d'un autre agent est introuvable");
            (await chefV.PostAsync($"/api/notifications/{recue.Id}/lue", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
            (await chefV.GetFromJsonAsync<CompteurNotificationsDto>("/api/notifications/compteur"))!.NonLues.Should().Be(0);
            (await chefV.GetFromJsonAsync<PageDto<NotificationDto>>("/api/notifications"))!.Elements.Should().ContainSingle(n => n.EstLue);
        }
        finally
        {
            await cibleCx.DisposeAsync();
            await autreCx.DisposeAsync();
        }
    }

    [Fact]
    public async Task Le_hub_exige_une_authentification()
    {
        using var f = Fabrique();
        var r = await f.CreateClient().PostAsync(NotificationsHub.Chemin + "/negotiate?negotiateVersion=1", null);
        r.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Un_type_desactive_ne_produit_ni_notification_ni_diffusion_et_les_autres_restent_actifs()
    {
        await SemerAsync();
        using var f = Fabrique();
        var chefV = Client(f, "chefV");

        var preferences = await chefV.GetFromJsonAsync<List<PreferenceNotificationDto>>("/api/notifications/preferences");
        preferences.Should().Contain(p => p.Type == "AFFECTATION_RECUE" && p.EstActive).And.OnlyContain(p => p.EstActive);
        (await chefV.PutAsJsonAsync("/api/notifications/preferences/AFFECTATION_RECUE", new ModifierPreferenceNotificationDto(false))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await chefV.PutAsJsonAsync("/api/notifications/preferences/INCONNU", new ModifierPreferenceNotificationDto(false))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chefV.GetFromJsonAsync<List<PreferenceNotificationDto>>("/api/notifications/preferences"))!
            .Single(p => p.Type == "AFFECTATION_RECUE").EstActive.Should().BeFalse();

        var (cx, recues) = await ConnecterAsync(f, "chefV");
        try
        {
            await AffecterAVAsync(f);
            await Task.Delay(500);
            lock (recues) { recues.Should().BeEmpty(); }
            (await chefV.GetFromJsonAsync<CompteurNotificationsDto>("/api/notifications/compteur"))!.NonLues.Should().Be(0);

            // Réactivé : la notification suivante est bien produite.
            (await chefV.PutAsJsonAsync("/api/notifications/preferences/AFFECTATION_RECUE", new ModifierPreferenceNotificationDto(true))).StatusCode.Should().Be(HttpStatusCode.NoContent);
            await AffecterAVAsync(f);
            (await AttendreAsync(() => { lock (recues) { return recues.Count == 1; } })).Should().BeTrue();
        }
        finally
        {
            await cx.DisposeAsync();
        }
    }

    [Fact]
    public async Task Tout_lire_et_le_resume_quotidien_ne_concernent_que_les_non_lues_des_types_actifs_de_chaque_agent()
    {
        await SemerAsync();
        var dossier = Path.Combine(Path.GetTempPath(), "gp-notif-" + _sfx);
        try
        {
            using var f = Fabrique(dossier);
            using (var scope = f.Services.CreateScope())
            {
                var publicateur = scope.ServiceProvider.GetRequiredService<IPublicateurEvenements>();
                var projet = Guid.CreateVersion7();
                // chefV : deux alertes (une lue ensuite) ; chefV2 : une alerte d'un type qu'il désactive ; dir : aucune.
                await publicateur.PublierAsync(new AlerteNonAffectation(projet, Guid.CreateVersion7(), Id("V1"), Id("chefV"), 4));
                await publicateur.PublierAsync(new AlerteNonAffectation(projet, Guid.CreateVersion7(), Id("V1"), Id("chefV"), 5));
                await publicateur.PublierAsync(new AlerteNonAffectation(projet, Guid.CreateVersion7(), Id("V2"), Id("chefV2"), 6));
            }

            var chefV = Client(f, "chefV");
            var chefV2 = Client(f, "chefV2");
            (await chefV2.PutAsJsonAsync("/api/notifications/preferences/ALERTE_NON_AFFECTATION", new ModifierPreferenceNotificationDto(false))).StatusCode.Should().Be(HttpStatusCode.NoContent);

            using (var scope = f.Services.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<ResumeNotificationsOrchestrator>().EnvoyerAsync();
            }

            var mails = Directory.GetFiles(dossier, "*.eml").Select(p => File.ReadAllText(p).Replace("=\r\n", "", StringComparison.Ordinal))
                .Where(t => t.Contains(_sfx + "@x.ma", StringComparison.Ordinal)).ToList();
            mails.Should().ContainSingle("un seul courriel : chefV2 a désactivé le type, dir n'a rien", "chefV");
            mails[0].Should().Contain($"To: chefV{_sfx}@x.ma").And.Contain("2 notification(s)").And.Contain("5 jour(s) sans r&#233;ponse");

            (await chefV.PostAsync("/api/notifications/tout-lu", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
            (await chefV.GetFromJsonAsync<CompteurNotificationsDto>("/api/notifications/compteur"))!.NonLues.Should().Be(0);
        }
        finally
        {
            if (Directory.Exists(dossier))
            {
                Directory.Delete(dossier, true);
            }
        }
    }
}
