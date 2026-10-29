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
/// « Mon travail » (P6-T10, H-108) sur pg-test : prochaine tâche prête (priorité, puis date de début prévue), mes tickets ouverts,
/// transitions de ticket autorisées selon le rôle, absence de fuite hors périmètre. D1 (dir) → V1 (chefV) → S1 (chefS ; a1 membre, a2 observateur).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class MoiApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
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

    private async Task<Guid> TacheAsync(HttpClient chef, Guid p, Guid phase, string titre, PrioriteProjet priorite, int? debut = null)
    {
        var r = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto(titre, phase, Priorite: priorite, ResponsableId: Id("a1"),
            DateDebutPrevue: debut is { } d ? Aujourdhui.AddDays(d) : null));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<TacheDto>())!.Id;
    }

    private Task Terminer(Guid tache) => Executer($"""
        UPDATE planif.tache SET statut_id = (SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id
          WHERE w.code = 'WF_TACHE' AND s.code = 'TERMINEE') WHERE id = '{tache}'
        """);

    private static async Task<MaTacheDto?> ProchaineAsync(HttpClient c)
    {
        var r = await c.GetAsync("/api/moi/prochaine-tache");
        if (r.StatusCode == HttpStatusCode.NoContent)
        {
            return null;
        }

        r.StatusCode.Should().Be(HttpStatusCode.OK);
        return await r.Content.ReadFromJsonAsync<MaTacheDto>();
    }

    private Task<Guid> PhaseDeAsync(Guid p) => ScalarAsync($"SELECT id FROM planif.phase WHERE projet_id = '{p}' AND NOT est_supprime").ContinueWith(t => Guid.Parse(t.Result!));

    [Fact]
    public async Task La_prochaine_tache_est_la_plus_prioritaire_des_taches_pretes_puis_la_plus_proche_dans_le_temps()
    {
        await using var f = Fabrique();
        var (p, _) = await ProjetAsync(f);
        var chef = Client(f, "chefS");
        var phase = await PhaseDeAsync(p);
        var a1 = Client(f, "a1");

        (await ProchaineAsync(a1)).Should().BeNull("aucune tâche");
        var a = await TacheAsync(chef, p, phase, "A normale", PrioriteProjet.Normale);
        var tard = await TacheAsync(chef, p, phase, "Haute tard", PrioriteProjet.Haute, 5);
        var tot = await TacheAsync(chef, p, phase, "Haute tôt", PrioriteProjet.Haute, 2);
        var c = await TacheAsync(chef, p, phase, "C critique après A", PrioriteProjet.Critique);
        (await chef.PostAsJsonAsync(Url(p, "dependances"), new SaisieDependanceDto(a, c))).StatusCode.Should().Be(HttpStatusCode.Created);

        // C est critique mais son prédécesseur A n'est pas terminé : elle n'est pas prête.
        var premiere = await ProchaineAsync(a1);
        premiere!.Tache.Id.Should().Be(tot, "à priorité égale, la date de début prévue la plus proche");
        premiere.ProjetCode.Should().NotBeNullOrEmpty();
        await Terminer(tot);
        (await ProchaineAsync(a1))!.Tache.Id.Should().Be(tard);
        await Terminer(tard);
        (await ProchaineAsync(a1))!.Tache.Id.Should().Be(a);
        await Terminer(a);
        (await ProchaineAsync(a1))!.Tache.Id.Should().Be(c, "A terminée : la critique devient prête");
        (await ProchaineAsync(Client(f, "chefV"))).Should().BeNull("seul le responsable de la tâche la voit comme sienne");
    }

    [Fact]
    public async Task Mes_tickets_ne_contiennent_que_les_tickets_ouverts_assignes_a_l_utilisateur()
    {
        await using var f = Fabrique();
        var (p, t) = await ProjetAsync(f, "A");
        var chef = Client(f, "chefS");
        var type = await TypeAsync();
        async Task<TicketDto> Creer(string titre, string? assigne)
        {
            var r = await chef.PostAsJsonAsync(Url(p, "tickets"), new SaisieTicketDto(titre, t["A"], type, AssigneId: assigne is null ? null : Id(assigne)));
            r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
            return (await r.Content.ReadFromJsonAsync<TicketDto>())!;
        }

        var ouvert = await Creer("Ouvert", "a1");
        var clos = await Creer("Clos", "a1");
        var autre = await Creer("Autre", "a1");
        await Executer($"UPDATE planif.ticket SET assigne_id = '{Id("chefS")}' WHERE id = '{autre.Id}'"); // assigné à un autre agent
        await Creer("Libre", null);
        await EtatTicketAsync(clos.Id, "TERMINE");

        (await Client(f, "a1").GetFromJsonAsync<List<TicketDto>>("/api/moi/tickets"))!.Select(x => x.Id).Should().Equal(ouvert.Id);
        (await Client(f, "chefV").GetFromJsonAsync<List<TicketDto>>("/api/moi/tickets"))!.Should().BeEmpty();
    }

    [Fact]
    public async Task Hors_perimetre_apres_la_fin_de_l_appartenance_a_l_equipe_rien_n_est_renvoye()
    {
        await using var f = Fabrique();
        var (p, t) = await ProjetAsync(f, "A");
        var chef = Client(f, "chefS");
        var tache = await TacheAsync(chef, p, await PhaseDeAsync(p), "Mienne", PrioriteProjet.Haute);
        (await chef.PostAsJsonAsync(Url(p, "tickets"), new SaisieTicketDto("Mien", t["A"], await TypeAsync(), AssigneId: Id("a1")))).StatusCode.Should().Be(HttpStatusCode.Created);
        var a1 = Client(f, "a1");
        (await ProchaineAsync(a1))!.Tache.Id.Should().Be(tache);
        (await a1.GetFromJsonAsync<List<TicketDto>>("/api/moi/tickets"))!.Should().HaveCount(1);

        await Executer($"UPDATE projet.membre_projet SET date_debut = '{Aujourdhui.AddDays(-10):yyyy-MM-dd}', date_fin = '{Aujourdhui.AddDays(-1):yyyy-MM-dd}' WHERE projet_id = '{p}' AND agent_id = '{Id("a1")}'");

        (await a1.GetAsync(Url(p, "tickets"))).StatusCode.Should().Be(HttpStatusCode.NotFound, "le projet est sorti de son périmètre");
        (await ProchaineAsync(a1)).Should().BeNull();
        (await a1.GetFromJsonAsync<List<TicketDto>>("/api/moi/tickets"))!.Should().BeEmpty();
    }

    [Fact]
    public async Task Les_transitions_autorisees_dependent_du_role_de_projet()
    {
        await using var f = Fabrique();
        var (p, _) = await ProjetAsync(f);
        static string Cle(TransitionAutoriseeDto x) => x.Libelle ?? "";

        var membre = (await Client(f, "a1").GetFromJsonAsync<List<TransitionAutoriseeDto>>(Url(p, "tickets/transitions-autorisees")))!;
        membre.Select(Cle).Should().Contain("Prendre en charge").And.NotContain("Rejeter").And.NotContain("Rouvrir");
        membre.Should().OnlyContain(x => x.ProjetId == p);

        // Chef de projet : peut rejeter. Le directeur n'est pas membre : seulement les transitions ouvertes à tous.
        await Executer($"UPDATE projet.membre_projet SET role_projet = 'CHEF_PROJET' WHERE projet_id = '{p}' AND agent_id = '{Id("a1")}'");
        (await Client(f, "a1").GetFromJsonAsync<List<TransitionAutoriseeDto>>(Url(p, "tickets/transitions-autorisees")))!.Select(Cle).Should().Contain("Rejeter");
        (await Client(f, "dir").GetFromJsonAsync<List<TransitionAutoriseeDto>>(Url(p, "tickets/transitions-autorisees")))!.Select(Cle).Should().Contain("Prendre en charge").And.NotContain("Rejeter");
    }
}
