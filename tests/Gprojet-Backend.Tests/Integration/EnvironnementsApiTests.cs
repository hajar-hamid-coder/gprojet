using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Environnements d'un projet sur pg-test (P13-T01). D1 → V1 (chefV) → S1 (chefS ; a1, a2 ; delegS reçoit le droit d'affecter,
/// delegSans seulement celui de créer), S2 (chefS2 ; b1). Projets créés par le directeur, affectés à V1 puis S1 : EN_COURS.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class EnvironnementsApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private string Chemin(params string[] cles) => string.Join('.', cles.Select(c => Id(c).ToString("N")));

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "chefS2", "a1", "a2", "a3", "b1", "inactif", "delegS", "delegSans"];
        foreach (var k in agents.Concat(["D1", "V1", "S1", "S2"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, Chemin("D1"), "dir"),
            ("V1", "DIVISION", "D1", Chemin("D1", "V1"), "chefV"),
            ("S1", "SERVICE", "V1", Chemin("D1", "V1", "S1"), "chefS"),
            ("S2", "SERVICE", "V1", Chemin("D1", "V1", "S2"), "chefS2"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        foreach (var a in new[] { "a1", "a2", "a3", "inactif", "delegS", "delegSans" })
        {
            rattachement[a] = "S1";
        }

        rattachement["b1"] = "S2";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', {(a == "inactif" ? "false" : "true")});\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30):yyyy-MM-dd}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        var debut = Aujourdhui.AddDays(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var fin = Aujourdhui.AddDays(10).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        sql += $"""
            INSERT INTO org.delegation (delegant_id, delegataire_id, entite_id, date_debut, date_fin, peut_creer_projet, peut_affecter) VALUES
              ('{Id("chefS")}', '{Id("delegS")}', '{Id("S1")}', '{debut}', '{fin}', false, true),
              ('{Id("chefS")}', '{Id("delegSans")}', '{Id("S1")}', '{debut}', '{fin}', true, false);
            """;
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

    private async Task<Guid> ProjetEnCoursAsync(WebApplicationFactory<Program> f)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet suivi", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        foreach (var (agent, role) in new[] { ("a1", RoleDeProjet.Membre), ("a2", RoleDeProjet.Observateur) })
        {
            (await Client(f, "chefS").PostAsJsonAsync(Url(p, "membres"), new AjouterMembreDto(Id(agent), role))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        return p;
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static SaisieEnvironnementDto Dev(Guid? responsable = null, string? url = "https://dev.exemple.ma") =>
        new(TypeDeEnvironnement.Dev, "Développement", url, "srv-dev-01\nsrv-dev-02", responsable);

    private async Task<HttpResponseMessage> PostAsync(WebApplicationFactory<Program> f, Guid p, string acteur, SaisieEnvironnementDto dto) =>
        await Client(f, acteur).PostAsJsonAsync(Url(p, "environnements"), dto);

    [Fact]
    public async Task Cycle_complet_creation_liste_modification_suppression_puis_recreation_du_meme_type()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);

        var r = await PostAsync(f, p, "chefS", Dev(Id("a1")));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var cree = (await r.Content.ReadFromJsonAsync<EnvironnementDto>())!;
        cree.Should().Match<EnvironnementDto>(e => e.ProjetId == p && e.TypeEnvironnement == TypeDeEnvironnement.Dev && e.ResponsableId == Id("a1"));

        var liste = (await Client(f, "chefS").GetFromJsonAsync<List<EnvironnementDto>>(Url(p, "environnements")))!;
        liste.Should().ContainSingle().Which.ResponsableLibelle.Should().Be("Prenom Noma1");

        var maj = await Client(f, "chefS").PutAsJsonAsync(Url(p, $"environnements/{cree.Id}"), Dev(null, "http://dev2.exemple.ma/app"));
        maj.StatusCode.Should().Be(HttpStatusCode.OK, await maj.Content.ReadAsStringAsync());
        (await maj.Content.ReadFromJsonAsync<EnvironnementDto>())!.Should().Match<EnvironnementDto>(e => e.Url == "http://dev2.exemple.ma/app" && e.ResponsableId == null);

        (await Client(f, "chefS").DeleteAsync(Url(p, $"environnements/{cree.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client(f, "chefS").GetFromJsonAsync<List<EnvironnementDto>>(Url(p, "environnements")))!.Should().BeEmpty();
        (await PostAsync(f, p, "chefS", Dev())).StatusCode.Should().Be(HttpStatusCode.Created, "l'unicité ne porte pas sur les supprimés");
    }

    [Fact]
    public async Task Un_seul_environnement_par_type_et_projet_409_et_modification_vers_un_type_pris_409()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        (await PostAsync(f, p, "chefS", Dev())).StatusCode.Should().Be(HttpStatusCode.Created);
        (await PostAsync(f, p, "chefS", Dev())).StatusCode.Should().Be(HttpStatusCode.Conflict);

        var prod = (await (await PostAsync(f, p, "chefS", new(TypeDeEnvironnement.Prod, "Production"))).Content.ReadFromJsonAsync<EnvironnementDto>())!;
        (await Client(f, "chefS").PutAsJsonAsync(Url(p, $"environnements/{prod.Id}"), Dev())).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "chefS").PutAsJsonAsync(Url(p, $"environnements/{prod.Id}"), new SaisieEnvironnementDto(TypeDeEnvironnement.Prod, "Production bis")))
            .StatusCode.Should().Be(HttpStatusCode.OK, "un environnement peut être resauvegardé sur son propre type");
    }

    [Theory]
    [InlineData("ftp://dev.exemple.ma")]
    [InlineData("dev.exemple.ma")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://admin:secret@dev.exemple.ma")]
    public async Task Url_non_http_ou_avec_identifiants_400(string url)
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        (await PostAsync(f, p, "chefS", Dev(null, url))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Longueurs_bornees_nom_vide_et_type_inconnu_400()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        (await PostAsync(f, p, "chefS", new(TypeDeEnvironnement.Dev, ""))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await PostAsync(f, p, "chefS", new(TypeDeEnvironnement.Dev, new string('n', 101)))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await PostAsync(f, p, "chefS", new(TypeDeEnvironnement.Dev, "x", "https://" + new string('a', 500) + ".ma"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await PostAsync(f, p, "chefS", new(TypeDeEnvironnement.Dev, "x", Serveurs: new string('s', 1001)))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await PostAsync(f, p, "chefS", new((TypeDeEnvironnement)99, "x"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Observateur_lit_mais_ecrit_403_et_chef_hors_perimetre_404()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var cree = (await (await PostAsync(f, p, "chefS", Dev())).Content.ReadFromJsonAsync<EnvironnementDto>())!;

        (await Client(f, "a2").GetAsync(Url(p, "environnements"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await PostAsync(f, p, "a2", new(TypeDeEnvironnement.Prod, "Production"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "a2").PutAsJsonAsync(Url(p, $"environnements/{cree.Id}"), Dev())).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "a2").DeleteAsync(Url(p, $"environnements/{cree.Id}"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await PostAsync(f, p, "a1", new(TypeDeEnvironnement.Prod, "Production"))).StatusCode.Should().Be(HttpStatusCode.Created, "un membre non observateur écrit");

        (await Client(f, "chefS2").GetAsync(Url(p, "environnements"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await PostAsync(f, p, "chefS2", Dev())).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS2").PutAsJsonAsync(Url(p, $"environnements/{cree.Id}"), Dev())).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS2").DeleteAsync(Url(p, $"environnements/{cree.Id}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Responsable_hors_equipe_ou_inactif_422_et_environnement_d_un_autre_projet_404()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        foreach (var agent in new[] { "a3", "b1", "inactif" })
        {
            (await PostAsync(f, p, "chefS", Dev(Id(agent)))).StatusCode.Should().Be((HttpStatusCode)422, agent);
        }

        var autre = await ProjetEnCoursAsync(f);
        var cree = (await (await PostAsync(f, p, "chefS", Dev())).Content.ReadFromJsonAsync<EnvironnementDto>())!;
        (await Client(f, "chefS").PutAsJsonAsync(Url(autre, $"environnements/{cree.Id}"), Dev())).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
