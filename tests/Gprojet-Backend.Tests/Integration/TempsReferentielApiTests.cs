using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>Référentiels du temps sur pg-test (P7-T01) : catégories d'activité (désactivation sans perte d'historique), droits, paramètres.</summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class TempsReferentielApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private const string Base = "/api/temps/categories-activite";
    private const string BaseParametres = "/api/temps/parametres";
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Guid _entite = Guid.CreateVersion7();
    private readonly Guid _dir = Guid.CreateVersion7();
    private readonly Guid _simple = Guid.CreateVersion7();

    private string Mat(string a) => a + _sfx;

    public async Task InitializeAsync()
    {
        var chemin = _entite.ToString("N");
        await Executer($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{_entite}', 'D{_sfx}', 'Direction', 'DIRECTION', '{chemin}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{_dir}', '{Mat("dir")}', 'Dir', 'T', 'dir{_sfx}@x.ma', '{_entite}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{_simple}', '{Mat("simple")}', 'Simple', 'T', 'simple{_sfx}@x.ma', '{_entite}');
            INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{_dir}', '{_entite}', current_date - 30), ('{_simple}', '{_entite}', current_date - 30);
            UPDATE org.entite_organisationnelle SET responsable_id = '{_dir}' WHERE id = '{_entite}';
            """);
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

    private static async Task<T> LireAsync<T>(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<T>())!;

    [Fact]
    public async Task Categorie_desactivee_disparait_de_la_saisie_sans_toucher_a_l_historique()
    {
        await using var f = Fabrique();
        var admin = Client(f, "dir");
        var code = "C" + _sfx.ToUpperInvariant();
        var creee = await LireAsync<CategorieActiviteDto>(await admin.PostAsJsonAsync(Base, new CreerCategorieActiviteDto(code, "Catégorie test", true)));

        var feuille = Guid.CreateVersion7();
        var saisie = Guid.CreateVersion7();
        await Executer($"""
            INSERT INTO temps.feuille_temps (id, agent_id, semaine_debut) VALUES ('{feuille}', '{_dir}', '2026-10-05');
            INSERT INTO temps.saisie_temps (id, feuille_id, agent_id, date_saisie, duree_h, categorie_id)
            VALUES ('{saisie}', '{feuille}', '{_dir}', '2026-10-06', 2, '{creee.Id}');
            """);

        var desactivee = await admin.PutAsJsonAsync($"{Base}/{creee.Id}", new ModifierCategorieActiviteDto("Catégorie test", false, creee.Version));
        desactivee.StatusCode.Should().Be(HttpStatusCode.OK, await desactivee.Content.ReadAsStringAsync());

        // Masquée à la saisie, présente pour l'administration (inactive).
        (await admin.GetFromJsonAsync<CategorieActiviteDto[]>(Base))!.Should().NotContain(c => c.Id == creee.Id);
        (await admin.GetFromJsonAsync<CategorieActiviteDto[]>($"{Base}/administration"))!
            .Should().ContainSingle(c => c.Id == creee.Id).Which.Actif.Should().BeFalse();

        // Historique intact : la saisie référence toujours la catégorie, les deux lignes existent et ne sont pas supprimées.
        (await ScalarAsync($"SELECT categorie_id::text FROM temps.saisie_temps WHERE id = '{saisie}' AND NOT est_supprime")).Should().Be(creee.Id.ToString());
        (await ScalarAsync($"SELECT actif::text FROM temps.categorie_activite WHERE id = '{creee.Id}' AND NOT est_supprime")).Should().Be("false");
    }

    [Fact]
    public async Task Creation_et_administration_reservees_aux_administrateurs_code_unique()
    {
        await using var f = Fabrique();
        var admin = Client(f, "dir");
        var simple = Client(f, "simple");
        var code = "U" + _sfx.ToUpperInvariant();

        (await admin.PostAsJsonAsync(Base, new CreerCategorieActiviteDto(code, "Unique", false))).StatusCode.Should().Be(HttpStatusCode.Created);
        (await admin.PostAsJsonAsync(Base, new CreerCategorieActiviteDto(code, "Doublon", false))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await simple.PostAsJsonAsync(Base, new CreerCategorieActiviteDto("X" + _sfx.ToUpperInvariant(), "Interdit", true))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await simple.GetAsync($"{Base}/administration")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await simple.GetFromJsonAsync<CategorieActiviteDto[]>(Base))!.Should().Contain(c => c.Code == code);
    }

    [Fact]
    public async Task Parametres_temps_lisibles_par_tous_modifiables_par_l_administrateur_et_bornes()
    {
        await using var f = Fabrique();
        var admin = Client(f, "dir");
        var simple = Client(f, "simple");
        try
        {
            (await simple.PutAsJsonAsync(BaseParametres, new ParametresTempsDto(7m))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await admin.PutAsJsonAsync(BaseParametres, new ParametresTempsDto(0m))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await admin.PutAsJsonAsync(BaseParametres, new ParametresTempsDto(7.5m))).StatusCode.Should().Be(HttpStatusCode.OK);
            (await simple.GetFromJsonAsync<ParametresTempsDto>(BaseParametres))!.HeuresParJour.Should().Be(7.5m);
        }
        finally
        {
            // Le paramètre est partagé par toute la collection de tests : valeur de référence restaurée.
            await admin.PutAsJsonAsync(BaseParametres, new ParametresTempsDto(8m));
        }
    }
}
