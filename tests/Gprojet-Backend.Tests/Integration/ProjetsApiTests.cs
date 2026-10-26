using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Création de projet sur pg-test (P5-T02). D1 (dir) : V1 (chefV) puis S1 (chefS, simple) et S2 (chefS2, deleg).
/// chefS délègue S1 à deleg (droit de création) et à chefS2 (droit de création) ; à sansDroit (affectation seulement).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed partial class ProjetsApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private const string Base = "/api/projets";
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private string Chemin(params string[] cles) => string.Join('.', cles.Select(c => Id(c).ToString("N")));

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "chefS2", "simple", "deleg", "sansDroit"];
        foreach (var k in agents.Concat(["D1", "V1", "S1", "S2"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new (string Cle, string Niveau, string? Parent, string Chemin)[]
        {
            ("D1", "DIRECTION", null, Chemin("D1")), ("V1", "DIVISION", "D1", Chemin("D1", "V1")),
            ("S1", "SERVICE", "V1", Chemin("D1", "V1", "S1")), ("S2", "SERVICE", "V1", Chemin("D1", "V1", "S2")),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = new Dictionary<string, string>
        {
            ["dir"] = "D1",
            ["chefV"] = "V1",
            ["chefS"] = "S1",
            ["chefS2"] = "S2",
            ["simple"] = "S1",
            ["deleg"] = "S2",
            ["sansDroit"] = "S2",
        };
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}');\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30):yyyy-MM-dd}');\n"));
        var debut = Aujourdhui.AddDays(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var fin = Aujourdhui.AddDays(10).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        sql += $"""
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("dir")}' WHERE id = '{Id("D1")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("chefV")}' WHERE id = '{Id("V1")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("chefS")}' WHERE id = '{Id("S1")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("chefS2")}' WHERE id = '{Id("S2")}';
            INSERT INTO org.delegation (delegant_id, delegataire_id, entite_id, date_debut, date_fin, peut_creer_projet, peut_affecter) VALUES
              ('{Id("chefS")}', '{Id("deleg")}', '{Id("S1")}', '{debut}', '{fin}', true, false),
              ('{Id("chefS")}', '{Id("chefS2")}', '{Id("S1")}', '{debut}', '{fin}', true, false),
              ('{Id("chefS")}', '{Id("sansDroit")}', '{Id("S1")}', '{debut}', '{fin}', false, true);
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

    private CreerProjetDto Saisie(string intitule = "Projet test", Guid? entite = null) => new(intitule, _dev, EntiteId: entite);

    private static async Task<ProjetDto> CreeAsync(HttpResponseMessage r)
    {
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<ProjetDto>())!;
    }

    [GeneratedRegex(@"^PRJ-\d{4}-(\d{4,})$")]
    private static partial Regex FormatCode();

    private static int Numero(string code) => int.Parse(FormatCode().Match(code).Groups[1].Value, CultureInfo.InvariantCulture);

    [Fact]
    public async Task Les_entites_de_creation_sont_celles_dirigees_ou_deleguees_et_un_agent_recoit_403()
    {
        await using var f = Fabrique();
        var deux = await Client(f, "chefS2").GetFromJsonAsync<List<EntiteCreationDto>>($"{Base}/entites-creation");
        deux!.Select(e => e.Id).Should().BeEquivalentTo([Id("S1"), Id("S2")]);
        (await Client(f, "chefS").GetFromJsonAsync<List<EntiteCreationDto>>($"{Base}/entites-creation"))!.Select(e => e.Id).Should().Equal(Id("S1"));
        (await Client(f, "simple").GetAsync($"{Base}/entites-creation")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Un_agent_simple_ou_un_delegataire_sans_droit_de_creation_recoit_403()
    {
        await using var f = Fabrique();
        (await Client(f, "simple").PostAsJsonAsync(Base, Saisie())).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "sansDroit").PostAsJsonAsync(Base, Saisie())).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ScalarAsync($"SELECT count(*) FROM projet.projet WHERE createur_id IN ('{Id("simple")}', '{Id("sansDroit")}')")).Should().Be("0");
    }

    [Fact]
    public async Task Un_chef_de_service_cree_un_projet_EN_COURS_porte_par_son_service_avec_les_7_phases_DEV()
    {
        await using var f = Fabrique();
        var chefS = Client(f, "chefS");
        var r = await chefS.PostAsJsonAsync(Base, Saisie("Portail citoyen"));
        var projet = await CreeAsync(r);

        projet.Code.Should().MatchRegex(FormatCode().ToString());
        projet.Statut.Should().Be(StatutDeProjet.EnCours);
        projet.EntiteCreatriceId.Should().Be(Id("S1"));
        projet.EntitePorteuseId.Should().Be(Id("S1"));
        projet.CreateurId.Should().Be(Id("chefS"));
        projet.ChefProjetId.Should().BeNull();
        projet.Priorite.Should().Be(PrioriteProjet.Normale);
        projet.Phases.Select(p => p.Nom).Should().Equal("Cadrage", "Analyse", "Conception", "Développement", "Recette", "Déploiement", "Maintenance");
        projet.Phases.Select(p => (int)p.Ordre).Should().Equal(1, 2, 3, 4, 5, 6, 7);
        (await ScalarAsync($"SELECT chemin_entite::text FROM projet.projet WHERE id = '{projet.Id}'")).Should().Be(Chemin("D1", "V1", "S1"));
        (await ScalarAsync($"SELECT count(*) FROM planif.phase WHERE projet_id = '{projet.Id}' AND statut = 'A_VENIR'")).Should().Be("7");
        (await ScalarAsync($"SELECT count(*) FROM commun.historique WHERE cible_id = '{projet.Id}' AND action = 'CREATION'")).Should().Be("1");

        // Location du 201 : lisible par le créateur et sa hiérarchie, 404 hors périmètre.
        r.Headers.Location!.ToString().Should().Be($"/api/projets/{projet.Id}");
        (await chefS.GetFromJsonAsync<ProjetDto>(r.Headers.Location))!.Phases.Should().HaveCount(7);
        (await Client(f, "dir").GetAsync(r.Headers.Location)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "chefS2").GetAsync(r.Headers.Location)).StatusCode.Should().Be(HttpStatusCode.OK); // délégataire de S1
        (await Client(f, "simple").GetAsync(r.Headers.Location)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Un_directeur_ou_un_chef_de_division_cree_un_projet_EN_AFFECTATION_sans_entite_porteuse()
    {
        await using var f = Fabrique();
        foreach (var (agent, entite, chemin) in new[] { ("dir", "D1", Chemin("D1")), ("chefV", "V1", Chemin("D1", "V1")) })
        {
            var projet = await CreeAsync(await Client(f, agent).PostAsJsonAsync(Base, Saisie()));
            projet.Statut.Should().Be(StatutDeProjet.EnAffectation);
            projet.EntitePorteuseId.Should().BeNull();
            projet.EntiteCreatriceId.Should().Be(Id(entite));
            projet.Phases.Should().HaveCount(7);
            (await ScalarAsync($"SELECT chemin_entite::text FROM projet.projet WHERE id = '{projet.Id}'")).Should().Be(chemin);
        }
    }

    [Fact]
    public async Task Un_delegataire_cree_au_nom_de_l_entite_deleguee_et_doit_la_preciser_s_il_en_a_plusieurs()
    {
        await using var f = Fabrique();
        var parDelegation = await CreeAsync(await Client(f, "deleg").PostAsJsonAsync(Base, Saisie()));
        parDelegation.CreateurId.Should().Be(Id("deleg"));
        parDelegation.EntiteCreatriceId.Should().Be(Id("S1"));
        parDelegation.EntitePorteuseId.Should().Be(Id("S1"));
        parDelegation.Statut.Should().Be(StatutDeProjet.EnCours);

        // chefS2 dirige S2 et a reçu S1 : l'entité est obligatoire, et doit être l'une des deux.
        var chefS2 = Client(f, "chefS2");
        (await chefS2.PostAsJsonAsync(Base, Saisie())).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chefS2.PostAsJsonAsync(Base, Saisie(entite: Id("D1")))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await CreeAsync(await chefS2.PostAsJsonAsync(Base, Saisie(entite: Id("S1"))))).EntitePorteuseId.Should().Be(Id("S1"));
        (await CreeAsync(await chefS2.PostAsJsonAsync(Base, Saisie(entite: Id("S2"))))).EntitePorteuseId.Should().Be(Id("S2"));
    }

    [Fact]
    public async Task Saisie_invalide_type_inconnu_ou_inactif_sont_refuses()
    {
        await using var f = Fabrique();
        var chefS = Client(f, "chefS");
        var inactif = Guid.CreateVersion7();
        await Executer($"INSERT INTO projet.type_projet (id, code, libelle, actif) VALUES ('{inactif}', 'I{_sfx.ToUpperInvariant()}', 'Inactif', false);");

        (await chefS.PostAsJsonAsync(Base, Saisie(""))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chefS.PostAsJsonAsync(Base, Saisie() with { DateDebutPrevue = Aujourdhui, DateFinPrevue = Aujourdhui.AddDays(-1) })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chefS.PostAsJsonAsync(Base, Saisie() with { TypeProjetId = Guid.NewGuid() })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chefS.PostAsJsonAsync(Base, Saisie() with { TypeProjetId = inactif })).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Vingt_creations_paralleles_donnent_vingt_codes_distincts_et_consecutifs()
    {
        await using var f = Fabrique();
        var clients = Enumerable.Range(0, 20).Select(_ => Client(f, "chefS")).ToList();
        var reponses = await Task.WhenAll(clients.Select((c, i) => c.PostAsJsonAsync(Base, Saisie($"Parallèle {i}"))));
        var projets = await Task.WhenAll(reponses.Select(CreeAsync));

        var codes = projets.Select(p => p.Code).ToList();
        codes.Should().OnlyHaveUniqueItems().And.AllSatisfy(c => c.Should().MatchRegex(FormatCode().ToString()));
        var numeros = codes.Select(Numero).Order().ToList();
        numeros.Should().Equal(Enumerable.Range(numeros[0], 20));
        projets.Should().AllSatisfy(p => p.Phases.Should().HaveCount(7));
    }
}
