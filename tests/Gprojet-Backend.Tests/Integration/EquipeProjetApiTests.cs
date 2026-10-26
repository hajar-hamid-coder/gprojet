using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Équipe projet sur pg-test (P5-T04, H-077). D1 → V1 (chefV) → S1 (chefS ; a1, a2 ; delegS reçoit le droit d'affecter,
/// delegSans seulement celui de créer), S2 (chefS2 ; b1). Projets créés par le directeur, affectés à V1 puis S1 : EN_COURS.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class EquipeProjetApiTests(PgTestFixture pg) : IAsyncLifetime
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

    private static string Url(Guid projet, string suite = "membres") => $"/api/projets/{projet}/{suite}";

    private async Task<Guid> ProjetNonAffecteAsync(WebApplicationFactory<Program> f)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet équipe", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
    }

    /// <summary>Projet EN_COURS porté par S1 (chaîne dir → V1 → S1 jouée par l'API).</summary>
    private async Task<Guid> ProjetEnCoursAsync(WebApplicationFactory<Program> f)
    {
        var p = await ProjetNonAffecteAsync(f);
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        return p;
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<MembreProjetDto> AjouterAsync(WebApplicationFactory<Program> f, string acteur, Guid p, string agent,
        RoleDeProjet role = RoleDeProjet.Membre, decimal quota = 100m, HttpStatusCode attendu = HttpStatusCode.Created)
    {
        var r = await Client(f, acteur).PostAsJsonAsync(Url(p), new AjouterMembreDto(Id(agent), role, quota));
        r.StatusCode.Should().Be(attendu, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<MembreProjetDto>())!;
    }

    private async Task<HttpStatusCode> StatutAjoutAsync(WebApplicationFactory<Program> f, string acteur, Guid p, string agent, RoleDeProjet role = RoleDeProjet.Membre) =>
        (await Client(f, acteur).PostAsJsonAsync(Url(p), new AjouterMembreDto(Id(agent), role))).StatusCode;

    [Fact]
    public async Task Le_chef_du_service_ajoute_un_membre_de_son_service_et_un_observateur_d_un_autre()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);

        var membre = await AjouterAsync(f, "chefS", p, "a1", quota: 50m);
        membre.RoleProjet.Should().Be(RoleDeProjet.Membre);
        membre.QuotaPct.Should().Be(50m);
        membre.AffecteParId.Should().Be(Id("chefS"));
        membre.Avertissement.Should().BeNull();
        var obs = await AjouterAsync(f, "chefS", p, "b1", RoleDeProjet.Observateur); // agent du service S2

        var liste = (await Client(f, "chefS").GetFromJsonAsync<List<MembreProjetDto>>(Url(p)))!;
        liste.Select(m => m.AgentId).Should().BeEquivalentTo([Id("a1"), Id("b1")]);
        obs.RoleProjet.Should().Be(RoleDeProjet.Observateur);

        // Le membre voit désormais le projet et son équipe, sans pouvoir la gérer.
        (await Client(f, "a1").GetFromJsonAsync<List<MembreProjetDto>>(Url(p)))!.Should().HaveCount(2);
        (await StatutAjoutAsync(f, "a1", p, "a2")).Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Agent_d_un_autre_service_refuse_comme_membre_ou_chef_inactif_et_inconnu_aussi()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);

        (await StatutAjoutAsync(f, "chefS", p, "b1")).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAjoutAsync(f, "chefS", p, "inactif")).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAjoutAsync(f, "chefS", p, "inactif", RoleDeProjet.Observateur)).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await Client(f, "chefS").PostAsJsonAsync(Url(p), new AjouterMembreDto(Guid.NewGuid()))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await StatutAjoutAsync(f, "chefS", p, "a1", RoleDeProjet.ChefProjet)).Should().Be(HttpStatusCode.BadRequest); // se désigne, ne s'ajoute pas
        (await Client(f, "chefS").PostAsJsonAsync(Url(p), new AjouterMembreDto(Id("a1"), QuotaPct: 101m))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ScalarAsync($"SELECT count(*) FROM projet.membre_projet WHERE projet_id = '{p}'")).Should().Be("0");
    }

    [Fact]
    public async Task Quotas_cumules_au_dela_de_100_pour_cent_renvoient_un_avertissement_sans_bloquer()
    {
        await using var f = Fabrique();
        var p1 = await ProjetEnCoursAsync(f);
        var p2 = await ProjetEnCoursAsync(f);
        var p3 = await ProjetEnCoursAsync(f);

        (await AjouterAsync(f, "chefS", p1, "a1", quota: 60m)).Avertissement.Should().BeNull();
        var surcharge = await AjouterAsync(f, "chefS", p2, "a1", quota: 50m); // 110 %
        surcharge.Avertissement.Should().Contain("110");
        (await ScalarAsync($"SELECT count(*) FROM projet.membre_projet WHERE projet_id = '{p2}' AND NOT est_supprime")).Should().Be("1");

        // Exactement 100 % : pas d'avertissement.
        (await AjouterAsync(f, "chefS", p3, "a2", quota: 100m)).Avertissement.Should().BeNull();

        // Un observateur ne compte pas ; une modification qui ramène à 100 % supprime l'avertissement.
        await AjouterAsync(f, "chefS", p3, "a1", RoleDeProjet.Observateur, 100m);
        var r = await Client(f, "chefS").PutAsJsonAsync(Url(p2, $"membres/{surcharge.Id}"), new ModifierMembreDto(40m));
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        (await r.Content.ReadFromJsonAsync<MembreProjetDto>())!.Avertissement.Should().BeNull();
        var r2 = await Client(f, "chefS").PutAsJsonAsync(Url(p2, $"membres/{surcharge.Id}"), new ModifierMembreDto(70m));
        (await r2.Content.ReadFromJsonAsync<MembreProjetDto>())!.Avertissement.Should().Contain("130");

        // Périodes disjointes : pas de cumul.
        var autre = await ProjetEnCoursAsync(f);
        var disjoint = await Client(f, "chefS").PostAsJsonAsync(Url(autre), new AjouterMembreDto(Id("a1"), RoleDeProjet.Membre, 100m, Aujourdhui.AddYears(5), null));
        // chevauchement des fins ouvertes avec p1 et p2 (dates nulles) : tous deux comptent, la période future recouvre l'ouvert
        var membreFutur = (await disjoint.Content.ReadFromJsonAsync<MembreProjetDto>())!;
        membreFutur.Avertissement.Should().NotBeNull();
        await Executer($"UPDATE projet.membre_projet SET date_debut = '{Aujourdhui.AddYears(-3):yyyy-MM-dd}', date_fin = '{Aujourdhui.AddYears(-2):yyyy-MM-dd}' WHERE agent_id = '{Id("a1")}' AND projet_id IN ('{p1}', '{p2}')");
        var sansChevauchement = await Client(f, "chefS").PutAsJsonAsync(Url(autre, $"membres/{membreFutur.Id}"), new ModifierMembreDto(100m, Aujourdhui.AddYears(5)));
        (await sansChevauchement.Content.ReadFromJsonAsync<MembreProjetDto>())!.Avertissement.Should().BeNull();
    }

    [Fact]
    public async Task Chef_de_projet_membre_obligatoire_changement_et_retrait()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");

        (await chef.PutAsJsonAsync(Url(p, "chef-projet"), new DesignerChefProjetDto(Id("a1")))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity); // non membre
        var m1 = await AjouterAsync(f, "chefS", p, "a1");
        var m2 = await AjouterAsync(f, "chefS", p, "a2");
        var obs = await AjouterAsync(f, "chefS", p, "b1", RoleDeProjet.Observateur);
        (await chef.PutAsJsonAsync(Url(p, "chef-projet"), new DesignerChefProjetDto(Id("b1")))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity); // observateur
        (await chef.PutAsJsonAsync(Url(p, "chef-projet"), new DesignerChefProjetDto(Guid.Empty))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var r = await chef.PutAsJsonAsync(Url(p, "chef-projet"), new DesignerChefProjetDto(Id("a1")));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        (await r.Content.ReadFromJsonAsync<MembreProjetDto>())!.RoleProjet.Should().Be(RoleDeProjet.ChefProjet);
        (await ScalarAsync($"SELECT chef_projet_id FROM projet.projet WHERE id = '{p}'")).Should().Be(Id("a1").ToString());

        // Le rôle du chef ne change pas par modification directe.
        (await chef.PutAsJsonAsync(Url(p, $"membres/{m1.Id}"), new ModifierMembreDto(100m, RoleProjet: RoleDeProjet.Observateur))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        // Changement de chef : l'ancien redevient membre.
        (await chef.PutAsJsonAsync(Url(p, "chef-projet"), new DesignerChefProjetDto(Id("a2")))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await ScalarAsync($"SELECT chef_projet_id FROM projet.projet WHERE id = '{p}'")).Should().Be(Id("a2").ToString());
        (await ScalarAsync($"SELECT role_projet FROM projet.membre_projet WHERE id = '{m1.Id}'")).Should().Be("MEMBRE");
        (await ScalarAsync($"SELECT count(*) FROM projet.membre_projet WHERE projet_id = '{p}' AND role_projet = 'CHEF_PROJET'")).Should().Be("1");

        // Retirer le chef remet chef_projet_id à null ; suppression logique ; réajout possible.
        (await chef.DeleteAsync(Url(p, $"membres/{m2.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ScalarAsync($"SELECT chef_projet_id FROM projet.projet WHERE id = '{p}'")).Should().BeEmpty();
        (await ScalarAsync($"SELECT est_supprime FROM projet.membre_projet WHERE id = '{m2.Id}'")).Should().Be("True");
        (await chef.DeleteAsync(Url(p, $"membres/{m2.Id}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.GetFromJsonAsync<List<MembreProjetDto>>(Url(p)))!.Select(m => m.Id).Should().BeEquivalentTo([m1.Id, obs.Id]);
        await AjouterAsync(f, "chefS", p, "a2");
    }

    [Fact]
    public async Task Doublon_409_et_modification_du_role_quota_et_dates()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var m = await AjouterAsync(f, "chefS", p, "a1");
        await AjouterAsync(f, "chefS", p, "a1", attendu: HttpStatusCode.Conflict);

        var r = await Client(f, "chefS").PutAsJsonAsync(Url(p, $"membres/{m.Id}"), new ModifierMembreDto(25m, Aujourdhui, Aujourdhui.AddDays(30), RoleDeProjet.Observateur));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        var maj = (await r.Content.ReadFromJsonAsync<MembreProjetDto>())!;
        (maj.RoleProjet, maj.QuotaPct, maj.DateDebut, maj.DateFin).Should().Be((RoleDeProjet.Observateur, 25m, (DateOnly?)Aujourdhui, (DateOnly?)Aujourdhui.AddDays(30)));
        (await Client(f, "chefS").PutAsJsonAsync(Url(p, $"membres/{m.Id}"), new ModifierMembreDto(25m, Aujourdhui.AddDays(5), Aujourdhui))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client(f, "chefS").PutAsJsonAsync(Url(p, $"membres/{Guid.NewGuid()}"), new ModifierMembreDto(25m))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Droits_perimetre_et_projet_non_porte()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);

        (await StatutAjoutAsync(f, "chefS2", p, "a1")).Should().Be(HttpStatusCode.NotFound); // hors périmètre
        (await Client(f, "chefS2").GetAsync(Url(p))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await StatutAjoutAsync(f, "chefV", p, "a1")).Should().Be(HttpStatusCode.Forbidden); // voit le projet, ne dirige pas le service porteur
        (await StatutAjoutAsync(f, "dir", p, "a1")).Should().Be(HttpStatusCode.Forbidden);
        (await StatutAjoutAsync(f, "delegSans", p, "a1")).Should().Be(HttpStatusCode.Forbidden);
        (await StatutAjoutAsync(f, "delegS", p, "a1")).Should().Be(HttpStatusCode.Created); // délégataire du droit d'affecter

        var nonPorte = await ProjetNonAffecteAsync(f);
        // H-079 : la garde PeutGererEquipe (403) précède la règle « projet non porté » (422) pour un projet visible.
        (await StatutAjoutAsync(f, "dir", nonPorte, "a1")).Should().Be(HttpStatusCode.Forbidden);
        (await StatutAjoutAsync(f, "chefS", Guid.NewGuid(), "a1")).Should().Be(HttpStatusCode.NotFound);

        await Executer($"UPDATE projet.projet SET statut = 'SUSPENDU' WHERE id = '{p}'");
        (await StatutAjoutAsync(f, "chefS", p, "a2")).Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Ajouts_concurrents_du_meme_agent_un_seul_gagne()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var statuts = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => StatutAjoutAsync(f, "chefS", p, "a3")));

        statuts.Count(s => s == HttpStatusCode.Created).Should().Be(1);
        statuts.Count(s => s == HttpStatusCode.Conflict).Should().Be(3);
        (await ScalarAsync($"SELECT count(*) FROM projet.membre_projet WHERE projet_id = '{p}' AND NOT est_supprime")).Should().Be("1");
    }
}
