using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// API des agents sur pg-test. D1 (dir1) : V1 (chef1) puis S1 (agS1, simple, agS1b, agS1c), V2 (chef2) puis S3 (agS3).
/// Compétences : C1 (agS1 niveau 3, agS3 niveau 5), C2 (simple niveau 2). dir1 voit tout D1 ; chef1 voit V1 et S1 seulement.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class AgentsApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private string Chemin(params string[] cles) => string.Join('.', cles.Select(c => Id(c).ToString("N")));

    public async Task InitializeAsync()
    {
        string[] agents = ["dir1", "chef1", "chef2", "agS1", "simple", "agS1b", "agS1c", "agS3"];
        foreach (var k in agents.Concat(["D1", "V1", "V2", "S1", "S3", "C1", "C2", "F1"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new (string Cle, string Niveau, string? Parent, string Chemin)[]
        {
            ("D1", "DIRECTION", null, Chemin("D1")), ("V1", "DIVISION", "D1", Chemin("D1", "V1")), ("V2", "DIVISION", "D1", Chemin("D1", "V2")),
            ("S1", "SERVICE", "V1", Chemin("D1", "V1", "S1")), ("S3", "SERVICE", "V2", Chemin("D1", "V2", "S3")),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var affectation = new Dictionary<string, string>
        {
            ["dir1"] = "D1",
            ["chef1"] = "V1",
            ["chef2"] = "V2",
            ["agS1"] = "S1",
            ["simple"] = "S1",
            ["agS1b"] = "S1",
            ["agS1c"] = "S1",
            ["agS3"] = "S3",
        };
        var debut = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}{_sfx}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(affectation[a])}');\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(affectation[a])}', '{debut:yyyy-MM-dd}');\n"));
        sql += $"""
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("dir1")}' WHERE id = '{Id("D1")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("chef1")}' WHERE id = '{Id("V1")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("chef2")}' WHERE id = '{Id("V2")}';
            INSERT INTO org.competence (id, code, libelle) VALUES ('{Id("C1")}', 'C1{_sfx}', 'Compétence 1'), ('{Id("C2")}', 'C2{_sfx}', 'Compétence 2');
            INSERT INTO org.fonction (id, code, libelle) VALUES ('{Id("F1")}', 'F1{_sfx}', 'Analyste {_sfx}');
            UPDATE org.agent SET fonction_id = '{Id("F1")}' WHERE id = '{Id("agS1")}';
            INSERT INTO org.agent_competence (agent_id, competence_id, niveau) VALUES
              ('{Id("agS1")}', '{Id("C1")}', 3), ('{Id("agS3")}', '{Id("C1")}', 5), ('{Id("simple")}', '{Id("C2")}', 2);
            """;
        await Executer(sql);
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

    private WebApplicationFactory<Program> Fabrique() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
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

    private static async Task<AgentDto> LireAsync(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<AgentDto>())!;

    private async Task<AgentDto> ObtenirAsync(HttpClient http, string cle) =>
        await http.GetFromJsonAsync<AgentDto>($"/api/organisation/agents/{Id(cle)}") ?? throw new InvalidOperationException();

    private static async Task<PageDto<AgentDto>> RechercherAsync(HttpClient http, string requete) =>
        (await http.GetFromJsonAsync<PageDto<AgentDto>>("/api/organisation/agents?" + requete))!;

    [Fact]
    public async Task Le_referentiel_des_competences_est_lisible_par_tout_agent_authentifie_et_trie_par_libelle()
    {
        using var f = Fabrique();
        var http = Client(f, "simple");

        var competences = await http.GetFromJsonAsync<CompetenceDto[]>("/api/organisation/competences");

        var ids = competences!.Select(c => c.Id).ToList();
        ids.IndexOf(Id("C1")).Should().BeLessThan(ids.IndexOf(Id("C2")));
        competences.Should().Contain(c => c.Id == Id("C1") && c.Code == "C1" + _sfx && c.Libelle == "Compétence 1");
        competences.Should().Contain(c => c.Id == Id("C2"));
        (await f.CreateClient().GetAsync("/api/organisation/competences")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task La_fiche_et_la_liste_portent_le_libelle_de_la_fonction_et_l_historique_celui_de_l_entite()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");

        (await ObtenirAsync(http, "agS1")).FonctionLibelle.Should().Be("Analyste " + _sfx);
        (await ObtenirAsync(http, "simple")).FonctionLibelle.Should().BeNull();
        var page = await RechercherAsync(http, "matricule=" + Mat("agS1"));
        page.Elements.Should().ContainSingle().Which.FonctionLibelle.Should().Be("Analyste " + _sfx);
        var rattachements = await http.GetFromJsonAsync<RattachementDto[]>($"/api/organisation/agents/{Id("agS1")}/rattachements");
        rattachements.Should().ContainSingle().Which.EntiteLibelle.Should().Be("E S1");
    }

    [Fact]
    public async Task Une_mutation_donne_deux_rattachements_dont_un_seul_ouvert()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");
        var agent = await ObtenirAsync(http, "agS1");

        var reponse = await http.PostAsJsonAsync($"/api/organisation/agents/{Id("agS1")}/muter", new MuterAgentDto(Id("S3"), "Réorganisation", agent.Version));

        reponse.StatusCode.Should().Be(HttpStatusCode.OK, await reponse.Content.ReadAsStringAsync());
        var mute = await LireAsync(reponse);
        mute.EntiteId.Should().Be(Id("S3"));
        mute.EntiteCode.Should().Be("S3" + _sfx);
        var rattachements = await http.GetFromJsonAsync<RattachementDto[]>($"/api/organisation/agents/{Id("agS1")}/rattachements");
        rattachements.Should().HaveCount(2);
        rattachements!.Where(r => r.DateFin is null).Should().ContainSingle().Which.EntiteId.Should().Be(Id("S3"));
        var aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
        rattachements.Single(r => r.EntiteId == Id("S1")).DateFin.Should().Be(aujourdhui.AddDays(-1));
        (await ScalarAsync($"SELECT entite_id FROM org.agent WHERE id = '{Id("agS1")}'")).Should().Be(Id("S3").ToString());
    }

    [Fact]
    public async Task Un_second_rattachement_ouvert_est_refuse_par_la_base()
    {
        var act = () => Executer($"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id("agS1")}', '{Id("S3")}', current_date)");

        (await act.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("23505");
    }

    [Fact]
    public async Task Muter_un_responsable_en_poste_ou_vers_une_entite_inconnue_est_refuse()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");
        var chef = await ObtenirAsync(http, "chef1");

        var responsable = await http.PostAsJsonAsync($"/api/organisation/agents/{Id("chef1")}/muter", new MuterAgentDto(Id("V2"), null, chef.Version));
        var inconnue = await http.PostAsJsonAsync($"/api/organisation/agents/{Id("agS1b")}/muter", new MuterAgentDto(Guid.NewGuid(), null, 0));

        responsable.StatusCode.Should().Be(HttpStatusCode.Conflict);
        inconnue.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ScalarAsync($"SELECT count(*) FROM org.rattachement WHERE agent_id = '{Id("chef1")}'")).Should().Be("1");
    }

    [Fact]
    public async Task La_recherche_par_competence_renvoie_les_bons_agents_dans_le_perimetre()
    {
        using var f = Fabrique();

        var tous = await RechercherAsync(Client(f, "dir1"), $"competenceId={Id("C1")}");
        var experts = await RechercherAsync(Client(f, "dir1"), $"competenceId={Id("C1")}&niveauMin=4");
        var chef1 = await RechercherAsync(Client(f, "chef1"), $"competenceId={Id("C1")}");

        tous.Elements.Select(a => a.Id).Should().BeEquivalentTo([Id("agS1"), Id("agS3")]);
        tous.Total.Should().Be(2);
        tous.Elements.Single(a => a.Id == Id("agS1")).Competences.Should().ContainSingle().Which.Niveau.Should().Be(3);
        experts.Elements.Select(a => a.Id).Should().BeEquivalentTo([Id("agS3")]);
        chef1.Elements.Select(a => a.Id).Should().BeEquivalentTo([Id("agS1")], "agS3 est hors du périmètre de chef1");
    }

    [Fact]
    public async Task La_recherche_filtre_par_nom_matricule_et_entite()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");

        var parNom = await RechercherAsync(http, $"nom={("nomagS3" + _sfx).ToUpperInvariant()}");
        var parMatricule = await RechercherAsync(http, $"matricule=AGS1B{_sfx}");
        var parEntite = await RechercherAsync(http, $"entiteId={Id("V1")}");
        var joker = await RechercherAsync(http, "nom=%25");

        parNom.Elements.Select(a => a.Id).Should().BeEquivalentTo([Id("agS3")], "insensible à la casse");
        parMatricule.Elements.Select(a => a.Id).Should().BeEquivalentTo([Id("agS1b")]);
        parEntite.Elements.Select(a => a.Id).Should().BeEquivalentTo([Id("chef1"), Id("agS1"), Id("simple"), Id("agS1b"), Id("agS1c")], "sous-arbre de V1");
        joker.Total.Should().Be(0, "% est littéral");
    }

    [Fact]
    public async Task La_recherche_est_paginee_stable_et_protegee_contre_le_debordement()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");

        var p1 = await RechercherAsync(http, $"entiteId={Id("S1")}&taille=2&page=1");
        var p2 = await RechercherAsync(http, $"entiteId={Id("S1")}&taille=2&page=2");
        var p3 = await RechercherAsync(http, $"entiteId={Id("S1")}&taille=2&page=3");
        var enorme = await http.GetAsync($"/api/organisation/agents?entiteId={Id("S1")}&taille=100000&page=2147483647");

        p1.Total.Should().Be(4);
        p1.Elements.Should().HaveCount(2);
        p2.Elements.Should().HaveCount(2);
        p3.Elements.Should().BeEmpty();
        p1.Elements.Concat(p2.Elements).Select(a => a.Id).Should().OnlyHaveUniqueItems();
        p1.Elements.Concat(p2.Elements).Select(a => a.Nom).Should().BeInAscendingOrder();
        enorme.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Hors_perimetre_ecriture_403_lecture_404_et_chacun_voit_sa_fiche()
    {
        using var f = Fabrique();
        var agS3 = await ObtenirAsync(Client(f, "dir1"), "agS3");
        var modification = new ModifierAgentDto("Nouveau", "Prenom", $"nouveau{_sfx}@x.ma", null, null, 40m, agS3.Version);
        var chef1 = Client(f, "chef1");

        var ecriture = await chef1.PutAsJsonAsync($"/api/organisation/agents/{Id("agS3")}", modification);
        var muterVersHors = await chef1.PostAsJsonAsync($"/api/organisation/agents/{Id("agS1")}/muter", new MuterAgentDto(Id("S3"), null, 0));
        var lecture = await chef1.GetAsync($"/api/organisation/agents/{Id("agS3")}");
        var simple = Client(f, "simple");
        var saFiche = await simple.GetAsync($"/api/organisation/agents/{Id("simple")}");
        var autreFiche = await simple.GetAsync($"/api/organisation/agents/{Id("agS1")}");
        var ecritureSimple = await simple.PutAsJsonAsync($"/api/organisation/agents/{Id("simple")}", modification);
        var recherche = await RechercherAsync(simple, "nom=nom");

        ecriture.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        muterVersHors.StatusCode.Should().Be(HttpStatusCode.Forbidden, "S3 hors du périmètre de chef1");
        lecture.StatusCode.Should().Be(HttpStatusCode.NotFound);
        saFiche.StatusCode.Should().Be(HttpStatusCode.OK);
        autreFiche.StatusCode.Should().Be(HttpStatusCode.NotFound);
        ecritureSimple.StatusCode.Should().Be(HttpStatusCode.Forbidden, "politique Administration");
        recherche.Elements.Select(a => a.Id).Should().BeEquivalentTo([Id("simple")]);
        (await f.CreateClient().GetAsync("/api/organisation/agents")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Une_modification_concurrente_donne_409()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");
        var agent = await ObtenirAsync(http, "agS1c");

        var premiere = await http.PutAsJsonAsync($"/api/organisation/agents/{Id("agS1c")}", new ModifierAgentDto("Premier", "P", $"agS1c{_sfx}@x.ma", null, null, 35m, agent.Version));
        var perimee = await http.PutAsJsonAsync($"/api/organisation/agents/{Id("agS1c")}", new ModifierAgentDto("Second", "P", $"agS1c{_sfx}@x.ma", null, null, 35m, agent.Version));

        premiere.StatusCode.Should().Be(HttpStatusCode.OK);
        perimee.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ScalarAsync($"SELECT nom FROM org.agent WHERE id = '{Id("agS1c")}'")).Should().Be("Premier");
    }

    [Fact]
    public async Task Creer_un_agent_ouvre_son_rattachement_et_refuse_les_doublons()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");
        var dto = new CreerAgentDto("N" + _sfx, "Alami", "Sara", $"Sara{_sfx}@x.ma", null, Id("S1"), null);

        var creation = await http.PostAsJsonAsync("/api/organisation/agents", dto);
        var memeMatricule = await http.PostAsJsonAsync("/api/organisation/agents", dto with { Email = $"autre{_sfx}@x.ma" });
        var memeEmail = await http.PostAsJsonAsync("/api/organisation/agents", dto with { Matricule = "M" + _sfx, Email = dto.Email.ToUpperInvariant() });
        var invalide = await http.PostAsJsonAsync("/api/organisation/agents", dto with { Matricule = "Z" + _sfx, Email = "pas-un-email" });
        var horsPerimetre = await Client(f, "chef1").PostAsJsonAsync("/api/organisation/agents", dto with { Matricule = "Y" + _sfx, Email = $"y{_sfx}@x.ma", EntiteId = Id("S3") });

        creation.StatusCode.Should().Be(HttpStatusCode.Created);
        var cree = await LireAsync(creation);
        (await http.GetFromJsonAsync<RattachementDto[]>($"/api/organisation/agents/{cree.Id}/rattachements")).Should().ContainSingle().Which.DateFin.Should().BeNull();
        memeMatricule.StatusCode.Should().Be(HttpStatusCode.Conflict);
        memeEmail.StatusCode.Should().Be(HttpStatusCode.Conflict);
        invalide.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        horsPerimetre.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Definir_puis_retirer_une_competence()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");
        var url = $"/api/organisation/agents/{Id("agS1b")}/competences/{Id("C2")}";

        var ajout = await http.PutAsJsonAsync(url, new DefinirCompetenceDto(2));
        var maj = await http.PutAsJsonAsync(url, new DefinirCompetenceDto(5));
        var invalide = await http.PutAsJsonAsync(url, new DefinirCompetenceDto(6));
        var inconnue = await http.PutAsJsonAsync($"/api/organisation/agents/{Id("agS1b")}/competences/{Guid.NewGuid()}", new DefinirCompetenceDto(1));
        var retrait = await http.DeleteAsync(url);
        var retraitAbsent = await http.DeleteAsync(url);

        ajout.StatusCode.Should().Be(HttpStatusCode.OK);
        (await LireAsync(maj)).Competences.Should().ContainSingle().Which.Niveau.Should().Be(5);
        invalide.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        inconnue.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await LireAsync(retrait)).Competences.Should().BeEmpty();
        retraitAbsent.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
