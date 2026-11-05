using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Webhooks GitLab entrants (P12-T04) sur pg-test : charges utiles au format GitLab, jeton, rattachement par numéro de ticket, transitions
/// automatiques, imputation « Time 2h » et idempotence. D1 → V1 → S1 (chefS ; a1 membre dont le courriel est celui de l'auteur GitLab).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class WebhooksGitlabApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private const string Secret = "secret-de-test";
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "a1", "a2"];
        foreach (var k in agents.Concat(["D1", "V1", "S1"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, N("D1"), "dir"),
            ("V1", "DIVISION", "D1", $"{N("D1")}.{N("V1")}", "chefV"),
            ("S1", "SERVICE", "V1", $"{N("D1")}.{N("V1")}.{N("S1")}", "chefS"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["a1"] = rattachement["a2"] = "S1";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30):yyyy-MM-dd}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        await Executer(sql);
        _dev = Guid.Parse((await ScalarAsync("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime"))!);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task Executer(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private async Task<string?> ScalarAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (await new NpgsqlCommand(sql, c).ExecuteScalarAsync())?.ToString();
    }

    private WebApplicationFactory<Program> Fabrique() => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        b.UseSetting("Gitlab:SecretWebhook", Secret);
    });

    private HttpClient Client(WebApplicationFactory<Program> f, string agent)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private static string Url(Guid projet, string suite) => $"/api/projets/{projet}/{suite}";

    /// <summary>Projet EN_COURS porté par S1 avec une phase et les tâches demandées (titres = clés du dictionnaire rendu).</summary>
    private async Task<(Guid Projet, Dictionary<string, Guid> Taches)> ProjetAsync(WebApplicationFactory<Program> f, params string[] titres)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet tickets", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        var chef = Client(f, "chefS");
        foreach (var (agent, role) in new[] { ("a1", RoleDeProjet.Membre), ("a2", RoleDeProjet.Observateur) })
        {
            (await chef.PostAsJsonAsync(Url(p, "membres"), new AjouterMembreDto(Id(agent), role))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        await Executer($"UPDATE planif.phase SET est_supprime = true WHERE projet_id = '{p}'");
        var ph = await chef.PostAsJsonAsync(Url(p, "phases"), new SaisiePhaseDto("Réalisation"));
        ph.StatusCode.Should().Be(HttpStatusCode.Created, await ph.Content.ReadAsStringAsync());
        var phaseId = (await ph.Content.ReadFromJsonAsync<PhaseDto>())!.Id;
        var taches = new Dictionary<string, Guid>();
        foreach (var t in titres)
        {
            var rt = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto(t, phaseId));
            rt.StatusCode.Should().Be(HttpStatusCode.Created, await rt.Content.ReadAsStringAsync());
            taches[t] = (await rt.Content.ReadFromJsonAsync<TacheDto>())!.Id;
        }

        return (p, taches);
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<Guid> TypeAsync(string code = "BUG") =>
        Guid.Parse((await ScalarAsync($"SELECT id FROM planif.type_ticket WHERE code = '{code}' AND NOT est_supprime"))!);

    private async Task<uint> VersionTacheAsync(Guid tache) => uint.Parse((await ScalarAsync($"SELECT xmin::text FROM planif.tache WHERE id = '{tache}'"))!, CultureInfo.InvariantCulture);

    private Task EtatTacheAsync(Guid tache, string code) => Executer($"""
        UPDATE planif.tache SET statut_id = (SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id
          WHERE w.code = 'WF_TACHE' AND s.code = '{code}') WHERE id = '{tache}'
        """);

    private Task EtatTicketAsync(Guid ticket, string code) => Executer($"""
        UPDATE planif.ticket SET statut_id = (SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id
          WHERE w.code = 'WF_TICKET' AND s.code = '{code}') WHERE id = '{ticket}'
        """);

    private async Task<TicketDto> CreerTicketAsync(HttpClient c, Guid p, Guid tache, string titre, bool bloquant = false, string type = "BUG")
    {
        var r = await c.PostAsJsonAsync(Url(p, "tickets"), new SaisieTicketDto(titre, tache, await TypeAsync(type), EstBloquant: bloquant));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<TicketDto>())!;
    }

    private string EmailA1 => $"a1{_sfx}@x.ma";

    private static async Task<HttpResponseMessage> EnvoyerAsync(HttpClient c, string json, string? jeton = Secret)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/gitlab") { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
        if (jeton is not null)
        {
            requete.Headers.Add("X-Gitlab-Token", jeton);
        }

        return await c.SendAsync(requete);
    }

    private static string Push(string email, string branche, string sha, string message) => $$$"""
        {"object_kind":"push","event_name":"push","ref":"refs/heads/{{{branche}}}","user_email":"{{{email}}}","project":{"id":7,"path_with_namespace":"g/backend"},
         "commits":[{"id":"{{{sha}}}","message":{{{System.Text.Json.JsonSerializer.Serialize(message)}}},"url":"http://gl/g/backend/-/commit/{{{sha}}}","author":{"name":"A","email":"{{{email}}}"}}],"total_commits_count":1}
        """;

    private static string MergeRequest(string email, string action, string titre) => $$$"""
        {"object_kind":"merge_request","event_type":"merge_request","user":{"username":"a1","email":"{{{email}}}"},"project":{"id":7,"path_with_namespace":"g/backend"},
         "object_attributes":{"iid":12,"title":"{{{titre}}}","description":"","source_branch":"feature/x","target_branch":"main","action":"{{{action}}}","state":"opened","url":"http://gl/g/backend/-/merge_requests/12"}}
        """;

    [Fact]
    public async Task Jeton_absent_ou_faux_401_et_charge_trop_grande_413()
    {
        await using var f = Fabrique();
        var c = f.CreateClient();
        (await EnvoyerAsync(c, "{}", jeton: null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await EnvoyerAsync(c, "{}", jeton: "faux")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await EnvoyerAsync(c, "{}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await EnvoyerAsync(c, "pas du json")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await EnvoyerAsync(c, new string(' ', 1_100_000))).StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public async Task Push_cree_le_lien_et_impute_Time_2h_une_seule_fois_meme_rejoue()
    {
        await using var f = Fabrique();
        var (p, t) = await ProjetAsync(f, "A");
        var ticket = await CreerTicketAsync(Client(f, "chefS"), p, t["A"], "Bug login");
        var c = f.CreateClient();
        var sha = Guid.NewGuid().ToString("N") + "abcdefab";
        var charge = Push(EmailA1, "feature/" + ticket.Numero.ToLowerInvariant() + "-login", sha[..40], "Corrige le login" + (char)10 + (char)10 + "Time 2h");
        var r = await EnvoyerAsync(c, charge);
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        var resume = (await r.Content.ReadFromJsonAsync<Gprojet.Backend.Contracts.Gitlab.ResumeWebhookGitlabDto>())!;
        (resume.LiensCrees, resume.Transitions, resume.TempsImputes).Should().Be((1, 0, 1));
        (await ScalarAsync($"SELECT count(*) FROM commun.commentaire WHERE cible_id = '{ticket.Id}' AND contenu LIKE '%[gitlab:{sha[..40]}]%' AND auteur_id = '{Id("a1")}'")).Should().Be("1");
        (await ScalarAsync($"SELECT duree_h::text || source || reference_gitlab FROM temps.saisie_temps WHERE ticket_id = '{ticket.Id}'")).Should().Be($"2.00GITLAB{sha[..40]}");

        (await EnvoyerAsync(c, charge)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await ScalarAsync($"SELECT count(*) FROM commun.commentaire WHERE cible_id = '{ticket.Id}'")).Should().Be("1");
        (await ScalarAsync($"SELECT count(*) FROM temps.saisie_temps WHERE ticket_id = '{ticket.Id}'")).Should().Be("1");
    }

    [Fact]
    public async Task Merge_request_ouverte_met_En_revue_puis_fusionnee_A_tester_et_auteur_inconnu_est_ignore()
    {
        await using var f = Fabrique();
        var (p, t) = await ProjetAsync(f, "A");
        var ticket = await CreerTicketAsync(Client(f, "chefS"), p, t["A"], "Fonction");
        await EtatTicketAsync(ticket.Id, "EN_COURS");
        var c = f.CreateClient();
        async Task<string?> StatutAsync() => await ScalarAsync($"SELECT s.code FROM planif.ticket k JOIN planif.statut_workflow s ON s.id = k.statut_id WHERE k.id = '{ticket.Id}'");

        var inconnu = await EnvoyerAsync(c, MergeRequest("inconnu@x.ma", "open", $"{ticket.Numero} ajout"));
        (await inconnu.Content.ReadAsStringAsync()).Should().Contain("\"transitions\":0");
        (await StatutAsync()).Should().Be("EN_COURS");

        (await EnvoyerAsync(c, MergeRequest(EmailA1, "open", $"{ticket.Numero} ajout"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await StatutAsync()).Should().Be("EN_REVUE");
        (await EnvoyerAsync(c, MergeRequest(EmailA1, "update", $"{ticket.Numero} ajout"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await StatutAsync()).Should().Be("EN_REVUE");
        (await EnvoyerAsync(c, MergeRequest(EmailA1, "merge", $"{ticket.Numero} ajout"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await StatutAsync()).Should().Be("A_TESTER");
        (await ScalarAsync($"SELECT count(*) FROM commun.commentaire WHERE cible_id = '{ticket.Id}'")).Should().Be("1", "un seul lien par merge request");
    }
}
