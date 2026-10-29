using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Chronomètre (P7-T03, H-116) sur pg-test avec horloge simulée. D1, V1, S1 (chefS ; a1 membre, a2 observateur) :
/// 09:00 à 10:08 donne 1,25 h, un second démarrage arrête le premier avec sa saisie, un arrêt refusé garde le chronomètre actif.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ChronometreApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private const string Chrono = "/api/temps/chronometre";
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private static readonly DateOnly Mardi = new DateOnly(2090, 3, 7).AddDays(-(((int)new DateOnly(2090, 3, 7).DayOfWeek + 6) % 7)).AddDays(1);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private readonly HorlogeFactice _horloge = new() { Maintenant = new DateTimeOffset(Mardi.Year, Mardi.Month, Mardi.Day, 9, 0, 0, TimeSpan.Zero) };
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private void A(int heure, int minute) =>
        _horloge.Maintenant = new DateTimeOffset(Mardi.Year, Mardi.Month, Mardi.Day, heure, minute, 0, TimeSpan.Zero);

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
        b.ConfigureServices(s => s.AddSingleton<IHorloge>(_horloge));
    });

    private HttpClient Client(WebApplicationFactory<Program> f, string agent)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private static string Url(Guid projet, string suite) => $"/api/projets/{projet}/{suite}";

    /// <summary>Projet EN_COURS porté par S1 (a1 membre, a2 observateur) avec une tâche et deux tickets.</summary>
    private async Task<(Guid Projet, Guid Ticket1, Guid Ticket2)> ProjetAsync(WebApplicationFactory<Program> f)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet chrono", _dev));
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
        var phaseId = (await ph.Content.ReadFromJsonAsync<PhaseDto>())!.Id;
        var rt = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto("T1", phaseId));
        var tache = (await rt.Content.ReadFromJsonAsync<TacheDto>())!.Id;
        var type = Guid.Parse((await ScalarAsync("SELECT id FROM planif.type_ticket WHERE code = 'BUG' AND NOT est_supprime"))!);
        var tickets = new List<Guid>();
        for (var i = 0; i < 2; i++)
        {
            var rk = await chef.PostAsJsonAsync(Url(p, "tickets"), new SaisieTicketDto("Ticket " + i, tache, type));
            rk.StatusCode.Should().Be(HttpStatusCode.Created, await rk.Content.ReadAsStringAsync());
            tickets.Add((await rk.Content.ReadFromJsonAsync<TicketDto>())!.Id);
        }

        return (p, tickets[0], tickets[1]);
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static async Task<ChronometreDto> DemarrerOkAsync(HttpClient c, Guid ticket)
    {
        var r = await c.PostAsJsonAsync(Chrono, new DemarrerChronometreDto(ticket, null));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<ChronometreDto>())!;
    }

    [Fact]
    public async Task Demarrage_a_9h_arret_a_10h08_cree_une_saisie_CHRONO_de_1_25_h_puis_plus_de_chronometre()
    {
        await using var f = Fabrique();
        var (p, ticket, _) = await ProjetAsync(f);
        var a1 = Client(f, "a1");

        (await a1.GetAsync(Chrono)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        A(9, 0);
        var actif = await DemarrerOkAsync(a1, ticket);
        actif.ProjetId.Should().Be(p);
        actif.Debut.Should().Be(_horloge.Maintenant);
        (await a1.GetFromJsonAsync<ChronometreDto>(Chrono))!.Id.Should().Be(actif.Id);

        A(10, 8);
        var arret = await a1.PostAsync(Chrono + "/arreter", null);
        arret.StatusCode.Should().Be(HttpStatusCode.OK, await arret.Content.ReadAsStringAsync());
        var saisie = (await arret.Content.ReadFromJsonAsync<SaisieTempsDto>())!;
        saisie.DureeH.Should().Be(1.25m);
        saisie.DateSaisie.Should().Be(Mardi);
        saisie.TicketId.Should().Be(ticket);
        (await ScalarAsync($"SELECT source || '|' || to_char(chrono_debut AT TIME ZONE 'UTC', 'HH24:MI') || '|' || to_char(chrono_fin AT TIME ZONE 'UTC', 'HH24:MI') FROM temps.saisie_temps WHERE id = '{saisie.Id}'"))
            .Should().Be("CHRONO|09:00|10:08");

        (await a1.GetAsync(Chrono)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await a1.PostAsync(Chrono + "/arreter", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Second_demarrage_arrete_le_premier_avec_sa_saisie_et_un_seul_chronometre_reste_actif()
    {
        await using var f = Fabrique();
        var (_, ticket1, ticket2) = await ProjetAsync(f);
        var a1 = Client(f, "a1");

        A(9, 0);
        await DemarrerOkAsync(a1, ticket1);
        A(9, 30);
        var second = await DemarrerOkAsync(a1, ticket2);

        second.TicketId.Should().Be(ticket2);
        (await a1.GetFromJsonAsync<ChronometreDto>(Chrono))!.TicketId.Should().Be(ticket2);
        (await ScalarAsync($"SELECT count(*) FROM temps.chronometre WHERE agent_id = '{Id("a1")}' AND NOT est_supprime")).Should().Be("1");
        (await ScalarAsync($"SELECT duree_h::text || '|' || source FROM temps.saisie_temps WHERE agent_id = '{Id("a1")}' AND ticket_id = '{ticket1}'")).Should().Be("0.50|CHRONO");

        A(9, 45);
        var fin = (await (await a1.PostAsync(Chrono + "/arreter", null)).Content.ReadFromJsonAsync<SaisieTempsDto>())!;
        fin.TicketId.Should().Be(ticket2);
        fin.DureeH.Should().Be(0.25m);
    }

    [Fact]
    public async Task Arret_refuse_car_feuille_soumise_garde_le_chronometre_actif_et_demarrage_refuse_hors_equipe()
    {
        await using var f = Fabrique();
        var (_, ticket, _) = await ProjetAsync(f);
        var a1 = Client(f, "a1");

        // Chef de service hors équipe du projet : ticket visible mais pas membre.
        var refus = await Client(f, "dir").PostAsJsonAsync(Chrono, new DemarrerChronometreDto(ticket, null));
        refus.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        A(9, 0);
        await DemarrerOkAsync(a1, ticket);
        var lundi = Mardi.AddDays(-1);
        await Executer($"INSERT INTO temps.feuille_temps (agent_id, semaine_debut, statut) VALUES ('{Id("a1")}', '{lundi:yyyy-MM-dd}', 'SOUMISE')");

        A(10, 0);
        (await a1.PostAsync(Chrono + "/arreter", null)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await a1.GetFromJsonAsync<ChronometreDto>(Chrono))!.TicketId.Should().Be(ticket);
        (await ScalarAsync($"SELECT count(*) FROM temps.saisie_temps WHERE agent_id = '{Id("a1")}'")).Should().Be("0");
    }

    [Fact]
    public async Task Arret_refuse_quand_la_periode_est_verrouillee_par_le_circuit_de_validation()
    {
        await using var f = Fabrique();
        var (_, ticket, _) = await ProjetAsync(f);
        var a1 = Client(f, "a1");
        var lundi = Mardi.AddDays(-1);
        var categorie = Guid.CreateVersion7();
        await Executer($"INSERT INTO temps.categorie_activite (id, code, libelle, est_projet) VALUES ('{categorie}', 'H{_sfx}', 'Hors projet', false)");
        (await a1.PostAsJsonAsync("/api/temps/saisies", new SaisirTempsDto(lundi, 2m, categorie, null, null, null, 0))).StatusCode.Should().Be(HttpStatusCode.Created);
        var soumise = await a1.PostAsync($"/api/temps/feuilles/{lundi:yyyy-MM-dd}/soumission", null);
        var feuille = (await soumise.Content.ReadFromJsonAsync<FeuilleTempsDto>())!.Id!.Value;
        (await Client(f, "chefS").PostAsJsonAsync($"/api/temps/validations/{feuille}/decision", new DeciderFeuilleTempsDto(true))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client(f, "chefV").PostAsJsonAsync("/api/temps/verrouillages", new VerrouillerPeriodeDto(lundi, lundi.AddDays(6)))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await ScalarAsync($"SELECT statut FROM temps.feuille_temps WHERE id = '{feuille}'")).Should().Be("VERROUILLEE");

        A(9, 0);
        await DemarrerOkAsync(a1, ticket);
        A(10, 0);
        (await a1.PostAsync(Chrono + "/arreter", null)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await a1.GetFromJsonAsync<ChronometreDto>(Chrono))!.TicketId.Should().Be(ticket);
        (await ScalarAsync($"SELECT count(*) FROM temps.saisie_temps WHERE agent_id = '{Id("a1")}' AND source = 'CHRONO'")).Should().Be("0");
    }
}
