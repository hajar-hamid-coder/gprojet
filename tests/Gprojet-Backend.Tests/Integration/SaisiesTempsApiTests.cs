using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Feuilles de temps et saisies (P7-T02, H-114) sur pg-test. D1, V1, S1 (chefS ; a1 membre, a2 observateur) : règles une à une,
/// lecture seule selon le statut de la feuille, isolement entre agents et plafond de 24 h sous concurrence.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class SaisiesTempsApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private const string Saisies = "/api/temps/saisies";
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private static readonly DateOnly Lundi = LundiDe(new DateOnly(2090, 3, 7));
    private static readonly DateOnly Mardi = Lundi.AddDays(1);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private static DateOnly LundiDe(DateOnly j) => j.AddDays(-(((int)j.DayOfWeek + 6) % 7));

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

    /// <summary>Projet EN_COURS porté par S1 (a1 membre, a2 observateur) avec une phase et les tâches demandées.</summary>
    private async Task<(Guid Projet, Dictionary<string, Guid> Taches)> ProjetAsync(WebApplicationFactory<Program> f, params string[] titres)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet temps", _dev));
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

    private async Task<Guid> CategorieAsync(bool estProjet, bool actif = true)
    {
        var id = Guid.CreateVersion7();
        await Executer($"INSERT INTO temps.categorie_activite (id, code, libelle, est_projet, actif) VALUES ('{id}', 'T{id.ToString("N")[..20].ToUpperInvariant()}', 'Cat', {estProjet}, {actif});");
        return id;
    }

    private async Task<Guid> TicketAsync(HttpClient chef, Guid p, Guid tache)
    {
        var type = Guid.Parse((await ScalarAsync("SELECT id FROM planif.type_ticket WHERE code = 'BUG' AND NOT est_supprime"))!);
        var r = await chef.PostAsJsonAsync(Url(p, "tickets"), new SaisieTicketDto("Ticket", tache, type));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<TicketDto>())!.Id;
    }

    private static SaisirTempsDto Dto(Guid categorie, decimal h, DateOnly? jour = null, Guid? tache = null, Guid? ticket = null, uint version = 0) =>
        new(jour ?? Mardi, h, categorie, tache, ticket, null, version);

    private static async Task<HttpStatusCode> StatutAsync(Task<HttpResponseMessage> appel) => (await appel).StatusCode;

    private static async Task<SaisieTempsDto> CreerOkAsync(HttpClient c, SaisirTempsDto dto)
    {
        var r = await c.PostAsJsonAsync(Saisies, dto);
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<SaisieTempsDto>())!;
    }

    [Fact]
    public async Task Saisie_projet_nominale_deduit_le_projet_cree_la_feuille_a_la_demande_et_la_lecture_ne_cree_rien()
    {
        await using var f = Fabrique();
        var (p, taches) = await ProjetAsync(f, "T1");
        var a1 = Client(f, "a1");
        var projet = await CategorieAsync(true);

        var vide = (await a1.GetFromJsonAsync<FeuilleTempsDto>($"/api/temps/feuilles/{Mardi:yyyy-MM-dd}"))!;
        vide.Id.Should().BeNull();
        vide.SemaineDebut.Should().Be(Lundi);
        vide.Statut.Should().Be(StatutDeFeuilleTemps.Brouillon);
        (await ScalarAsync($"SELECT count(*) FROM temps.feuille_temps WHERE agent_id = '{Id("a1")}'")).Should().Be("0");

        var ticket = await TicketAsync(Client(f, "chefS"), p, taches["T1"]);
        var saisie = await CreerOkAsync(a1, Dto(projet, 3.5m, tache: taches["T1"], ticket: ticket));
        saisie.ProjetId.Should().Be(p);
        saisie.TicketId.Should().Be(ticket);

        var feuille = (await a1.GetFromJsonAsync<FeuilleTempsDto>($"/api/temps/feuilles/{Lundi:yyyy-MM-dd}"))!;
        feuille.Id.Should().NotBeNull();
        feuille.Saisies.Should().ContainSingle().Which.DureeH.Should().Be(3.5m);
        (await ScalarAsync($"SELECT count(*) FROM temps.feuille_temps WHERE agent_id = '{Id("a1")}'")).Should().Be("1");

        // Modification (jeton de concurrence) puis suppression logique.
        var modifiee = await a1.PutAsJsonAsync($"{Saisies}/{saisie.Id}", Dto(projet, 5m, tache: taches["T1"], version: saisie.Version));
        modifiee.StatusCode.Should().Be(HttpStatusCode.OK, await modifiee.Content.ReadAsStringAsync());
        (await StatutAsync(a1.PutAsJsonAsync($"{Saisies}/{saisie.Id}", Dto(projet, 6m, tache: taches["T1"], version: saisie.Version)))).Should().Be(HttpStatusCode.Conflict);
        (await StatutAsync(a1.DeleteAsync($"{Saisies}/{saisie.Id}"))).Should().Be(HttpStatusCode.NoContent);
        (await ScalarAsync($"SELECT est_supprime::text FROM temps.saisie_temps WHERE id = '{saisie.Id}'")).Should().Be("true");
    }

    [Fact]
    public async Task Hors_projet_accepte_sans_tache_et_refuse_avec_tache_projet_exige_la_tache_categorie_inactive_refusee()
    {
        await using var f = Fabrique();
        var (_, taches) = await ProjetAsync(f, "T1");
        var a1 = Client(f, "a1");
        var horsProjet = await CategorieAsync(false);
        var projet = await CategorieAsync(true);

        var s = await CreerOkAsync(a1, Dto(horsProjet, 2m));
        s.ProjetId.Should().BeNull();
        s.TacheId.Should().BeNull();
        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(horsProjet, 1m, tache: taches["T1"])))).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(projet, 1m)))).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(await CategorieAsync(false, actif: false), 1m)))).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(horsProjet, 0m)))).Should().Be(HttpStatusCode.BadRequest);
        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(horsProjet, 25m)))).Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Ticket_d_une_autre_tache_refuse_non_membre_refuse_projet_clos_refuse()
    {
        await using var f = Fabrique();
        var (p, taches) = await ProjetAsync(f, "T1", "T2");
        var a1 = Client(f, "a1");
        var projet = await CategorieAsync(true);
        var ticketT2 = await TicketAsync(Client(f, "chefS"), p, taches["T2"]);

        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(projet, 1m, tache: taches["T1"], ticket: ticketT2)))).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(projet, 1m, tache: taches["T2"], ticket: ticketT2)))).Should().Be(HttpStatusCode.Created);

        // chefS voit le projet (périmètre) sans en être membre : refus métier, pas 404.
        (await StatutAsync(Client(f, "chefS").PostAsJsonAsync(Saisies, Dto(projet, 1m, tache: taches["T1"])))).Should().Be(HttpStatusCode.UnprocessableEntity);
        // Tâche inconnue : 404.
        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(projet, 1m, tache: Guid.NewGuid())))).Should().Be(HttpStatusCode.NotFound);

        await Executer($"UPDATE projet.projet SET statut = 'CLOTURE' WHERE id = '{p}'");
        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(projet, 1m, tache: taches["T1"])))).Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Plafond_de_24_heures_par_jour_a_la_creation_et_a_la_modification()
    {
        await using var f = Fabrique();
        await ProjetAsync(f);
        var a1 = Client(f, "a1");
        var c = await CategorieAsync(false);

        var grosse = await CreerOkAsync(a1, Dto(c, 20m));
        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(c, 4.01m)))).Should().Be(HttpStatusCode.UnprocessableEntity);
        var petite = await CreerOkAsync(a1, Dto(c, 4m)); // 24 h pile : accepté
        (await StatutAsync(a1.PutAsJsonAsync($"{Saisies}/{petite.Id}", Dto(c, 5m, version: petite.Version)))).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(a1.PutAsJsonAsync($"{Saisies}/{grosse.Id}", Dto(c, 20m, jour: Mardi.AddDays(1), version: grosse.Version)))).Should().Be(HttpStatusCode.OK);
        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(c, 20.01m)))).Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Saisies_paralleles_ne_depassent_jamais_24_heures()
    {
        await using var f = Fabrique();
        await ProjetAsync(f);
        var c = await CategorieAsync(false);
        var clients = Enumerable.Range(0, 10).Select(_ => Client(f, "a2")).ToArray();

        var codes = await Task.WhenAll(clients.Select(cl => StatutAsync(cl.PostAsJsonAsync(Saisies, Dto(c, 5m)))));

        codes.Count(x => x == HttpStatusCode.Created).Should().Be(4);
        codes.Count(x => x == HttpStatusCode.UnprocessableEntity).Should().Be(6);
        (await ScalarAsync($"SELECT sum(duree_h)::text FROM temps.saisie_temps WHERE agent_id = '{Id("a2")}' AND date_saisie = '{Mardi:yyyy-MM-dd}' AND NOT est_supprime")).Should().Be("20.00");
        (await ScalarAsync($"SELECT count(*) FROM temps.feuille_temps WHERE agent_id = '{Id("a2")}' AND NOT est_supprime")).Should().Be("1");
    }

    [Theory]
    [InlineData("SOUMISE", false)]
    [InlineData("VALIDEE", false)]
    [InlineData("VERROUILLEE", false)]
    [InlineData("REJETEE", true)]
    [InlineData("BROUILLON", true)]
    public async Task Feuille_en_lecture_seule_selon_le_statut(string statut, bool modifiable)
    {
        await using var f = Fabrique();
        await ProjetAsync(f);
        var a1 = Client(f, "a1");
        var c = await CategorieAsync(false);
        var saisie = await CreerOkAsync(a1, Dto(c, 2m));
        await Executer($"UPDATE temps.feuille_temps SET statut = '{statut}', motif_rejet = 'motif' WHERE agent_id = '{Id("a1")}'");

        (await StatutAsync(a1.PostAsJsonAsync(Saisies, Dto(c, 1m)))).Should().Be(modifiable ? HttpStatusCode.Created : HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(a1.PutAsJsonAsync($"{Saisies}/{saisie.Id}", Dto(c, 3m, version: saisie.Version)))).Should().Be(modifiable ? HttpStatusCode.OK : HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(a1.DeleteAsync($"{Saisies}/{saisie.Id}"))).Should().Be(modifiable ? HttpStatusCode.NoContent : HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Un_agent_ne_voit_ni_ne_modifie_la_feuille_d_un_autre()
    {
        await using var f = Fabrique();
        await ProjetAsync(f);
        var c = await CategorieAsync(false);
        var saisie = await CreerOkAsync(Client(f, "a1"), Dto(c, 2m));
        var a2 = Client(f, "a2");

        (await a2.GetFromJsonAsync<FeuilleTempsDto>($"/api/temps/feuilles/{Lundi:yyyy-MM-dd}"))!.Saisies.Should().BeEmpty();
        (await StatutAsync(a2.PutAsJsonAsync($"{Saisies}/{saisie.Id}", Dto(c, 3m, version: saisie.Version)))).Should().Be(HttpStatusCode.NotFound);
        (await StatutAsync(a2.DeleteAsync($"{Saisies}/{saisie.Id}"))).Should().Be(HttpStatusCode.NotFound);
    }
}
