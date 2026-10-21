using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// API de l'organigramme sur pg-test. Deux directions (D1, D2) ; D1 : divisions V1 (services S1, S2) et V2 (service S3).
/// Le directeur de D1 (dir1) reçoit en plus une délégation sur D2 : son périmètre couvre les deux directions, ce qui permet de déplacer V1 vers D2.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class OrganigrammeApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];

    private Guid Id(string cle) => _ids[cle];

    private string Chemin(string cle) => string.Join('.', Ascendance(cle).Select(c => Id(c).ToString("N")));

    // Ascendance (racine d'abord) de chaque entité du jeu d'essai.
    private static IEnumerable<string> Ascendance(string cle) => cle switch
    {
        "D1" or "D2" => [cle],
        "V1" or "V2" => ["D1", cle],
        "S1" or "S2" => ["D1", "V1", cle],
        "S3" => ["D1", "V2", cle],
        _ => throw new ArgumentOutOfRangeException(nameof(cle)),
    };

    private string Mat(string agent) => agent + _sfx;

    public async Task InitializeAsync()
    {
        foreach (var k in new[] { "D1", "D2", "V1", "V2", "S1", "S2", "S3", "dir1", "dir2", "chef1", "chef2", "chefS1", "agentS2", "simple" })
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new[] { "D1", "D2", "V1", "V2", "S1", "S2", "S3" };
        var niveau = (string k) => k[0] switch { 'D' => "DIRECTION", 'V' => "DIVISION", _ => "SERVICE" };
        var parent = (string k) => Ascendance(k).SkipLast(1).LastOrDefault();
        var sql = string.Concat(entites.Select(k =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(k)}', '{k}{_sfx}', 'E {k}', '{niveau(k)}', " +
            $"{(parent(k) is { } p ? $"'{Id(p)}'" : "NULL")}, '{Chemin(k)}');\n"));
        var agents = new (string Cle, string Entite)[] { ("dir1", "D1"), ("dir2", "D2"), ("chef1", "V1"), ("chef2", "V2"), ("chefS1", "S1"), ("agentS2", "S2"), ("simple", "S1") };
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{Id(a.Cle)}', '{Mat(a.Cle)}', 'N', 'P', '{a.Cle}{_sfx}@x.ma', '{Id(a.Entite)}');\n"));
        var aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
        sql += $"""
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("dir1")}' WHERE id = '{Id("D1")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("dir2")}' WHERE id = '{Id("D2")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("chef1")}' WHERE id = '{Id("V1")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("chef2")}' WHERE id = '{Id("V2")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("chefS1")}' WHERE id = '{Id("S1")}';
            INSERT INTO org.delegation (delegant_id, delegataire_id, entite_id, date_debut, date_fin)
              VALUES ('{Id("dir2")}', '{Id("dir1")}', '{Id("D2")}', '{aujourdhui.AddDays(-2):yyyy-MM-dd}', '{aujourdhui.AddDays(2):yyyy-MM-dd}');
            INSERT INTO projet.projet (code, intitule, type_projet_id, createur_id, entite_creatrice_id, entite_porteuse_id, chemin_entite)
              SELECT 'P-' || e.code, 'Projet', (SELECT id FROM projet.type_projet LIMIT 1), '{Id("dir1")}', e.id, e.id, e.chemin
              FROM org.entite_organisationnelle e WHERE e.id IN ('{Id("V1")}', '{Id("S1")}');
            """;
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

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

    private static async Task<EntiteOrganisationnelleDto> LireAsync(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<EntiteOrganisationnelleDto>())!;

    private async Task<string?> ScalarAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (await new NpgsqlCommand(sql, c).ExecuteScalarAsync())?.ToString();
    }

    private Task<string?> CheminEntiteAsync(string cle) =>
        ScalarAsync($"SELECT chemin::text FROM org.entite_organisationnelle WHERE id = '{Id(cle)}'");

    private Task<string?> CheminProjetAsync(string cle) =>
        ScalarAsync($"SELECT chemin_entite::text FROM projet.projet WHERE entite_porteuse_id = '{Id(cle)}'");

    [Fact]
    public async Task Deplacer_une_division_met_a_jour_ses_services_et_les_projets_portes()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");
        var v1 = await LireAsync(await http.GetAsync($"/api/organisation/entites/{Id("V1")}"));

        var reponse = await http.PostAsJsonAsync($"/api/organisation/entites/{Id("V1")}/deplacer", new DeplacerEntiteDto(Id("D2"), v1.Version));

        reponse.StatusCode.Should().Be(HttpStatusCode.OK, await reponse.Content.ReadAsStringAsync());
        var attendu = $"{Id("D2"):N}.{Id("V1"):N}";
        (await LireAsync(reponse)).Chemin.Should().Be(attendu);
        (await CheminEntiteAsync("V1")).Should().Be(attendu);
        (await CheminEntiteAsync("S1")).Should().Be($"{attendu}.{Id("S1"):N}");
        (await CheminEntiteAsync("S2")).Should().Be($"{attendu}.{Id("S2"):N}");
        (await CheminEntiteAsync("S3")).Should().Be(Chemin("S3"), "hors sous-arbre : inchangé");
        (await CheminProjetAsync("V1")).Should().Be(attendu, "projet porté par la division elle-même");
        (await CheminProjetAsync("S1")).Should().Be($"{attendu}.{Id("S1"):N}");
        (await ScalarAsync($"SELECT count(*) FROM commun.historique WHERE cible_id = '{Id("V1")}' AND champ = 'chemin'")).Should().Be("1", "le déplacement de l'entité est tracé");
    }

    [Fact]
    public async Task Rattacher_un_service_a_une_direction_donne_400()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");
        var s2 = await LireAsync(await http.GetAsync($"/api/organisation/entites/{Id("S2")}"));

        var deplacement = await http.PostAsJsonAsync($"/api/organisation/entites/{Id("S2")}/deplacer", new DeplacerEntiteDto(Id("D1"), s2.Version));
        var creation = await http.PostAsJsonAsync("/api/organisation/entites", new CreerEntiteDto("N" + _sfx, "Nouveau", null, NiveauOrganigramme.Service, Id("D1")));

        deplacement.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        creation.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        deplacement.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        (await CheminEntiteAsync("S2")).Should().Be(Chemin("S2"));
    }

    [Fact]
    public async Task Un_agent_ne_dirige_qu_une_entite_409()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");
        var s2 = await LireAsync(await http.GetAsync($"/api/organisation/entites/{Id("S2")}"));

        // chefS1 dirige déjà S1.
        var reponse = await http.PutAsJsonAsync($"/api/organisation/entites/{Id("S2")}/responsable", new NommerResponsableDto(Id("chefS1"), s2.Version));
        var ok = await http.PutAsJsonAsync($"/api/organisation/entites/{Id("S2")}/responsable", new NommerResponsableDto(Id("agentS2"), s2.Version));

        reponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
        ok.StatusCode.Should().Be(HttpStatusCode.OK);
        (await LireAsync(ok)).ResponsableId.Should().Be(Id("agentS2"));
    }

    [Fact]
    public async Task Un_agent_simple_et_un_chef_hors_perimetre_sont_refuses_403()
    {
        using var f = Fabrique();
        var s1 = await LireAsync(await Client(f, "chefS1").GetAsync($"/api/organisation/entites/{Id("S1")}"));
        var modification = new ModifierEntiteDto("Libellé", null, s1.Version);

        var agent = await Client(f, "simple").PutAsJsonAsync($"/api/organisation/entites/{Id("S1")}", modification);
        var horsPerimetre = await Client(f, "chef2").PutAsJsonAsync($"/api/organisation/entites/{Id("S1")}", modification);
        var deplacementVersHors = await Client(f, "chef1").PostAsJsonAsync($"/api/organisation/entites/{Id("S1")}/deplacer", new DeplacerEntiteDto(Id("V2"), s1.Version));
        var dansPerimetre = await Client(f, "chefS1").PutAsJsonAsync($"/api/organisation/entites/{Id("S1")}", modification);

        agent.StatusCode.Should().Be(HttpStatusCode.Forbidden, "politique Administration");
        horsPerimetre.StatusCode.Should().Be(HttpStatusCode.Forbidden, "S1 hors du périmètre de chef2");
        deplacementVersHors.StatusCode.Should().Be(HttpStatusCode.Forbidden, "V2 hors du périmètre de chef1");
        dansPerimetre.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Une_modification_concurrente_donne_409()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");
        var s2 = await LireAsync(await http.GetAsync($"/api/organisation/entites/{Id("S2")}"));

        var premiere = await http.PutAsJsonAsync($"/api/organisation/entites/{Id("S2")}", new ModifierEntiteDto("Premier", null, s2.Version));
        var perimee = await http.PutAsJsonAsync($"/api/organisation/entites/{Id("S2")}", new ModifierEntiteDto("Second", null, s2.Version));

        premiere.StatusCode.Should().Be(HttpStatusCode.OK);
        perimee.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ScalarAsync($"SELECT libelle FROM org.entite_organisationnelle WHERE id = '{Id("S2")}'")).Should().Be("Premier");
    }

    [Fact]
    public async Task Un_deplacement_perime_annule_aussi_la_mise_a_jour_du_sous_arbre()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");
        var v1 = await LireAsync(await http.GetAsync($"/api/organisation/entites/{Id("V1")}"));
        await http.PutAsJsonAsync($"/api/organisation/entites/{Id("V1")}", new ModifierEntiteDto("Modifié", null, v1.Version));

        var reponse = await http.PostAsJsonAsync($"/api/organisation/entites/{Id("V1")}/deplacer", new DeplacerEntiteDto(Id("D2"), v1.Version));

        reponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await CheminEntiteAsync("S1")).Should().Be(Chemin("S1"), "transaction annulée");
        (await CheminProjetAsync("V1")).Should().Be(Chemin("V1"));
    }

    [Fact]
    public async Task Creer_puis_desactiver_et_refus_si_sous_entites_actives()
    {
        using var f = Fabrique();
        var http = Client(f, "dir1");

        var creation = await http.PostAsJsonAsync("/api/organisation/entites", new CreerEntiteDto("N" + _sfx, "Nouveau", "NV", NiveauOrganigramme.Service, Id("V2")));
        var doublon = await http.PostAsJsonAsync("/api/organisation/entites", new CreerEntiteDto("N" + _sfx, "Autre", null, NiveauOrganigramme.Service, Id("V2")));
        var direction = await http.PostAsJsonAsync("/api/organisation/entites", new CreerEntiteDto("DX" + _sfx, "Direction", null, NiveauOrganigramme.Direction, null));
        var invalide = await http.PostAsJsonAsync("/api/organisation/entites", new CreerEntiteDto("", "Sans code", null, NiveauOrganigramme.Service, Id("V2")));
        var v2 = await LireAsync(await http.GetAsync($"/api/organisation/entites/{Id("V2")}"));
        var refus = await http.PostAsJsonAsync($"/api/organisation/entites/{Id("V2")}/desactiver", new VersionEntiteDto(v2.Version));

        creation.StatusCode.Should().Be(HttpStatusCode.Created);
        var cree = await LireAsync(creation);
        cree.Chemin.Should().Be($"{Chemin("V2")}.{cree.Id:N}");
        doublon.StatusCode.Should().Be(HttpStatusCode.Conflict);
        direction.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        invalide.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        refus.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var desactivee = await http.PostAsJsonAsync($"/api/organisation/entites/{cree.Id}/desactiver", new VersionEntiteDto(cree.Version));
        desactivee.StatusCode.Should().Be(HttpStatusCode.OK);
        (await LireAsync(desactivee)).Actif.Should().BeFalse();
    }

    [Fact]
    public async Task La_lecture_est_limitee_au_perimetre()
    {
        using var f = Fabrique();

        var arbre = await Client(f, "chef1").GetFromJsonAsync<EntiteOrganisationnelleDto[]>("/api/organisation/entites");
        var horsPerimetre = await Client(f, "chef1").GetAsync($"/api/organisation/entites/{Id("S3")}");
        var agent = await Client(f, "simple").GetFromJsonAsync<JsonElement>("/api/organisation/entites");
        var anonyme = await f.CreateClient().GetAsync("/api/organisation/entites");

        arbre!.Where(e => e.Code.EndsWith(_sfx, StringComparison.Ordinal)).Select(e => e.Id).Should().BeEquivalentTo([Id("V1"), Id("S1"), Id("S2")]);
        horsPerimetre.StatusCode.Should().Be(HttpStatusCode.NotFound);
        agent.GetArrayLength().Should().Be(0);
        anonyme.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task La_liste_porte_le_responsable_et_l_effectif_direct()
    {
        using var f = Fabrique();

        var arbre = await Client(f, "chef1").GetFromJsonAsync<EntiteOrganisationnelleDto[]>("/api/organisation/entites");
        var v1 = arbre!.Single(e => e.Id == Id("V1"));
        var s1 = arbre!.Single(e => e.Id == Id("S1"));
        var s2 = arbre!.Single(e => e.Id == Id("S2"));

        v1.ResponsableNom.Should().Be("P N");
        v1.Effectif.Should().Be(1, "seuls les agents rattachés directement sont comptés");
        s1.Effectif.Should().Be(2);
        s2.ResponsableNom.Should().BeNull();
        s2.Effectif.Should().Be(1);
    }
}
