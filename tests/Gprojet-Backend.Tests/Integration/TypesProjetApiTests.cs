using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>Types de projet et modèles de phases sur pg-test (P5-T01) : réordonnancement, suppression d'un type utilisé, droits.</summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class TypesProjetApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private const string Base = "/api/projets/types-projet";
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
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{_dir}', '{Mat("dir")}', 'Dir', 'P', 'dir{_sfx}@x.ma', '{_entite}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{_simple}', '{Mat("simple")}', 'Simple', 'P', 'simple{_sfx}@x.ma', '{_entite}');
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

    private static DefinirModelePhaseDto Phase(string nom, ModeEnchainementPhase mode = ModeEnchainementPhase.Sequentiel, decimal? pct = null) =>
        new(nom, null, null, null, mode, pct);

    private static async Task<T> LireAsync<T>(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<T>())!;

    [Fact]
    public async Task Reordonner_et_supprimer_un_modele_gardent_des_ordres_1_a_n_sans_trou_ni_doublon()
    {
        await using var f = Fabrique();
        var admin = Client(f, "dir");
        var type = await LireAsync<TypeProjetDto>(await admin.PostAsJsonAsync(Base, new CreerTypeProjetDto("T" + _sfx.ToUpperInvariant(), "Type test", null)));

        var ids = new List<Guid>();
        foreach (var nom in new[] { "A", "B", "C", "D" })
        {
            var r = await admin.PostAsJsonAsync($"{Base}/{type.Id}/modeles-phases", Phase(nom));
            r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
            ids.Add((await LireAsync<ModelePhaseDto>(r)).Id);
        }

        var ordre = await admin.PutAsJsonAsync($"{Base}/{type.Id}/modeles-phases/ordre", new ReordonnerModelesPhasesDto([ids[3], ids[0], ids[2], ids[1]]));
        ordre.StatusCode.Should().Be(HttpStatusCode.OK, await ordre.Content.ReadAsStringAsync());
        var apres = await admin.GetFromJsonAsync<ModelePhaseDto[]>($"{Base}/{type.Id}/modeles-phases");
        apres!.Select(m => m.Nom).Should().Equal("D", "A", "C", "B");
        apres!.Select(m => (int)m.Ordre).Should().Equal(1, 2, 3, 4);

        (await admin.DeleteAsync($"{Base}/{type.Id}/modeles-phases/{ids[0]}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var restants = await admin.GetFromJsonAsync<ModelePhaseDto[]>($"{Base}/{type.Id}/modeles-phases");
        restants!.Select(m => m.Nom).Should().Equal("D", "C", "B");
        restants!.Select(m => (int)m.Ordre).Should().Equal(1, 2, 3);

        // Liste incomplète, doublon, identifiant étranger : refus, ordre inchangé.
        (await admin.PutAsJsonAsync($"{Base}/{type.Id}/modeles-phases/ordre", new ReordonnerModelesPhasesDto([ids[3], ids[2]]))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await admin.PutAsJsonAsync($"{Base}/{type.Id}/modeles-phases/ordre", new ReordonnerModelesPhasesDto([ids[3], ids[3], ids[2]]))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await admin.PutAsJsonAsync($"{Base}/{type.Id}/modeles-phases/ordre", new ReordonnerModelesPhasesDto([ids[3], ids[2], Guid.NewGuid()]))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await admin.GetFromJsonAsync<ModelePhaseDto[]>($"{Base}/{type.Id}/modeles-phases"))!.Select(m => m.Nom).Should().Equal("D", "C", "B");
    }

    [Fact]
    public async Task Suppression_d_un_type_utilise_donne_409_sinon_suppression_logique_avec_ses_modeles()
    {
        await using var f = Fabrique();
        var admin = Client(f, "dir");
        var utilise = await LireAsync<TypeProjetDto>(await admin.PostAsJsonAsync(Base, new CreerTypeProjetDto("U" + _sfx.ToUpperInvariant(), "Utilisé", null)));
        var libre = await LireAsync<TypeProjetDto>(await admin.PostAsJsonAsync(Base, new CreerTypeProjetDto("L" + _sfx.ToUpperInvariant(), "Libre", null)));
        await admin.PostAsJsonAsync($"{Base}/{libre.Id}/modeles-phases", Phase("Cadrage"));
        await Executer($"""
            INSERT INTO projet.projet (code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
            VALUES ('PRJ-{_sfx}', 'Projet test', '{utilise.Id}', '{_dir}', '{_entite}', '{_entite:N}');
            """);

        var refus = await admin.DeleteAsync($"{Base}/{utilise.Id}");
        refus.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await refus.Content.ReadAsStringAsync()).Should().Contain("Conflit");

        // Un type utilisé peut être désactivé.
        var desactive = await admin.PutAsJsonAsync($"{Base}/{utilise.Id}", new ModifierTypeProjetDto("Utilisé", null, false, utilise.Version));
        desactive.StatusCode.Should().Be(HttpStatusCode.OK);
        (await LireAsync<TypeProjetDto>(desactive)).Actif.Should().BeFalse();

        (await admin.DeleteAsync($"{Base}/{libre.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await admin.GetAsync($"{Base}/{libre.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ScalarAsync($"SELECT count(*) FROM projet.modele_phase WHERE type_projet_id = '{libre.Id}' AND NOT est_supprime")).Should().Be("0");
    }

    [Fact]
    public async Task Regles_de_saisie_droits_et_concurrence()
    {
        await using var f = Fabrique();
        var admin = Client(f, "dir");
        var simple = Client(f, "simple");
        var code = "R" + _sfx.ToUpperInvariant();
        var type = await LireAsync<TypeProjetDto>(await admin.PostAsJsonAsync(Base, new CreerTypeProjetDto(code, "Règles", null)));

        (await admin.PostAsJsonAsync(Base, new CreerTypeProjetDto(code, "Doublon", null))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await simple.PostAsJsonAsync(Base, new CreerTypeProjetDto("X" + _sfx.ToUpperInvariant(), "Interdit", null))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await simple.GetFromJsonAsync<TypeProjetDto[]>(Base))!.Should().Contain(t => t.Id == type.Id);

        // pct_min_chevauchement : requis si et seulement si CHEVAUCHEMENT.
        var url = $"{Base}/{type.Id}/modeles-phases";
        (await admin.PostAsJsonAsync(url, Phase("Sans pct", ModeEnchainementPhase.Chevauchement))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await admin.PostAsJsonAsync(url, Phase("Pct superflu", ModeEnchainementPhase.Sequentiel, 20))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var ok = await admin.PostAsJsonAsync(url, Phase("Recouvre", ModeEnchainementPhase.Chevauchement, 30));
        ok.StatusCode.Should().Be(HttpStatusCode.Created, await ok.Content.ReadAsStringAsync());
        var modele = await LireAsync<ModelePhaseDto>(ok);
        modele.ModeEnchainement.Should().Be(ModeEnchainementPhase.Chevauchement);
        modele.Ordre.Should().Be(1);

        // Version périmée : 409.
        var maj = await admin.PutAsJsonAsync($"{Base}/{type.Id}", new ModifierTypeProjetDto("Règles 2", null, true, type.Version));
        maj.StatusCode.Should().Be(HttpStatusCode.OK);
        (await admin.PutAsJsonAsync($"{Base}/{type.Id}", new ModifierTypeProjetDto("Règles 3", null, true, type.Version))).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
