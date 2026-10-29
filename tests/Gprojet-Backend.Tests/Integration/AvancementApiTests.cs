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
/// Remontée d'avancement et de charge ticket, tâche, phase, projet (P6-T08, H-103) sur pg-test. D1, V1, S1 (chefS ; a1 membre, a2 observateur).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class AvancementApiTests(PgTestFixture pg) : IAsyncLifetime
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

    private async Task<Guid> TypeAsync() =>
        Guid.Parse((await ScalarAsync("SELECT id FROM planif.type_ticket WHERE code = 'BUG' AND NOT est_supprime"))!);

    private static async Task<Guid> PhaseAsync(HttpClient chef, Guid p, SaisiePhaseDto saisie)
    {
        var r = await chef.PostAsJsonAsync(Url(p, "phases"), saisie);
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<PhaseDto>())!.Id;
    }

    private static async Task<Guid> TacheAsync(HttpClient chef, Guid p, Guid phase, string titre, decimal charge)
    {
        var r = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto(titre, phase, ChargeEstimeeH: charge));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<TacheDto>())!.Id;
    }

    private async Task<Guid> TicketAsync(HttpClient chef, Guid p, Guid tache, string titre, decimal estimation)
    {
        var r = await chef.PostAsJsonAsync(Url(p, "tickets"), new SaisieTicketDto(titre, tache, await TypeAsync(), EstimationH: estimation, ResteAFaireH: estimation));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<TicketDto>())!.Id;
    }

    /// <summary>Fait avancer le ticket jusqu'à TERMINE par le workflow standard (OUVERT, EN_COURS, EN_REVUE, A_TESTER, TERMINE).</summary>
    private async Task TerminerAsync(HttpClient chef, Guid p, Guid ticket)
    {
        foreach (var code in new[] { "EN_COURS", "EN_REVUE", "A_TESTER", "TERMINE" })
        {
            var cible = Guid.Parse((await ScalarAsync($"SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.code = 'WF_TICKET' AND s.code = '{code}'"))!);
            var version = uint.Parse((await ScalarAsync($"SELECT xmin::text FROM planif.ticket WHERE id = '{ticket}'"))!, CultureInfo.InvariantCulture);
            var r = await chef.PostAsJsonAsync(Url(p, $"tickets/{ticket}/transition"), new TransiterTicketDto(cible, version));
            r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        }
    }

    private async Task VerifierAsync(string niveau, Guid id, decimal avancement, decimal? charge = null, decimal? reste = null)
    {
        var (table, colCharge) = niveau switch
        {
            "tache" => ("planif.tache", "charge_estimee_h"),
            "phase" => ("planif.phase", "charge_estimee_h"),
            _ => ("projet.projet", "charge_estimee_jh"),
        };
        var colReste = niveau == "tache" ? "reste_a_faire_h" : "0";
        var ligne = (await ScalarAsync($"SELECT avancement_pct || '|' || {colCharge} || '|' || {colReste} FROM {table} WHERE id = '{id}'"))!.Split('|');
        decimal V(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);
        V(ligne[0]).Should().Be(avancement, $"avancement {niveau}");
        if (charge is { } c)
        {
            V(ligne[1]).Should().Be(c, $"charge {niveau}");
        }

        if (reste is { } r)
        {
            V(ligne[2]).Should().Be(r, $"reste {niveau}");
        }
    }

    [Fact]
    public async Task Ticket_termine_remonte_avancement_tache_phase_et_projet_puis_second_ticket()
    {
        await using var f = Fabrique();
        var (p, _) = await ProjetAsync(f);
        await Executer($"UPDATE planif.phase SET est_supprime = true WHERE projet_id = '{p}'"); // phase par défaut de l'aide : écartée
        var chef = Client(f, "chefS");
        var phase = await PhaseAsync(chef, p, new SaisiePhaseDto("Réalisation"));
        // A : charge propre 10 h (ignorée : elle a des tickets) ; B : 10 h sans ticket.
        var a = await TacheAsync(chef, p, phase, "A", 10);
        var b = await TacheAsync(chef, p, phase, "B", 10);
        var t1 = await TicketAsync(chef, p, a, "T1", 6);
        var t2 = await TicketAsync(chef, p, a, "T2", 4);
        await VerifierAsync("tache", a, 0, reste: 10);
        await VerifierAsync("phase", phase, 0, 20);

        // T1 (6 h) terminé : A = (10 - 4) / 10 = 60 %, reste 4 h ; B sans ticket = 0 % pour 10 h.
        // Phase = (60 x 10 + 0 x 10) / 20 = 30 %, charge 20 h. Projet : 20 h / 8 = 2,5 j-h, 30 %.
        await TerminerAsync(chef, p, t1);
        await VerifierAsync("tache", a, 60, reste: 4);
        await VerifierAsync("tache", b, 0, reste: 10);
        await VerifierAsync("phase", phase, 30, 20);
        await VerifierAsync("projet", p, 30, 2.5m);

        // T2 terminé aussi : A = 100 %, reste 0 ; phase = (100 x 10 + 0 x 10) / 20 = 50 %.
        await TerminerAsync(chef, p, t2);
        await VerifierAsync("tache", a, 100, reste: 0);
        await VerifierAsync("phase", phase, 50, 20);
        await VerifierAsync("projet", p, 50, 2.5m);

        // Un 3e ticket ouvert de 4 h : A = (14 - 4) / 14 = 71,43 % ; supprimé, A revient à 100 %.
        var t3 = await TicketAsync(chef, p, a, "T3", 4);
        await VerifierAsync("tache", a, 71.43m, reste: 4);
        await VerifierAsync("phase", phase, 41.67m, 24); // (71,43 x 14 + 0 x 10) / 24 = 41,67
        (await chef.DeleteAsync(Url(p, $"tickets/{t3}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        await VerifierAsync("tache", a, 100, reste: 0);
    }

    [Fact]
    public async Task Avancement_de_la_phase_precedente_debloque_le_demarrage_en_chevauchement()
    {
        await using var f = Fabrique();
        var (p, _) = await ProjetAsync(f);
        await Executer($"UPDATE planif.phase SET est_supprime = true WHERE projet_id = '{p}'"); // phase par défaut de l'aide : écartée
        var chef = Client(f, "chefS");
        var n = await PhaseAsync(chef, p, new SaisiePhaseDto("N"));
        var n1 = await PhaseAsync(chef, p, new SaisiePhaseDto("N+1", ModeEnchainement: ModeEnchainementPhase.Chevauchement, PctMinChevauchement: 50m));
        var tache = await TacheAsync(chef, p, n, "A", 10);
        var t1 = await TicketAsync(chef, p, tache, "T1", 6);
        await TicketAsync(chef, p, tache, "T2", 4);
        (await chef.PostAsync(Url(p, $"phases/{n}/demarrage"), null)).StatusCode.Should().Be(HttpStatusCode.OK);

        (await chef.PostAsync(Url(p, $"phases/{n1}/demarrage"), null)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "N à 0 % < 50 %");

        // T1 (6 h sur 10 h) terminé : N = 60 % >= 50 %, sans SQL direct sur l'avancement.
        await TerminerAsync(chef, p, t1);
        await VerifierAsync("phase", n, 60);
        var d = await chef.PostAsync(Url(p, $"phases/{n1}/demarrage"), null);
        d.StatusCode.Should().Be(HttpStatusCode.OK, await d.Content.ReadAsStringAsync());
    }
}
