using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// API de régénération (P11-T05) sur pg-test, espace de travail dans un dossier temporaire : périmètre (404), droits (403 pour l'observateur
/// en application, lecture permise), prévisualisation sans écriture, application dans le dossier dérivé du projet et du modèle, exécution
/// enregistrée (SUCCES, nombre de fichiers, rapport JSON), régénération à l'identique, demande invalide (400), modèle validé régénérable.
/// D1 (dir) → V1 (chefV) → S1 (chefS ; a2 observateur) ; D2 (dir2) est un autre périmètre.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class RegenerationApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private readonly string _espace = Directory.CreateTempSubdirectory("gp-espace-").FullName;
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private string Chemin(params string[] cles) => string.Join('.', cles.Select(c => Id(c).ToString("N")));

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "a2", "dir2"];
        foreach (var k in agents.Concat(["D1", "V1", "S1", "D2"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, Chemin("D1"), "dir"),
            ("V1", "DIVISION", "D1", Chemin("D1", "V1"), "chefV"),
            ("S1", "SERVICE", "V1", Chemin("D1", "V1", "S1"), "chefS"),
            ("D2", "DIRECTION", null, Chemin("D2"), "dir2"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["a2"] = "S1";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30):yyyy-MM-dd}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        await Executer(sql);
        _dev = Guid.Parse((await ScalarAsync("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime"))!);
    }

    public Task DisposeAsync()
    {
        GenerationBackendCompileTests.Supprimer(_espace);
        return Task.CompletedTask;
    }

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
        b.UseSetting("Generation:EspaceTravail", _espace);
    });

    private HttpClient Client(WebApplicationFactory<Program> f, string agent)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private static async Task<T> Ok<T>(Task<HttpResponseMessage> appel, HttpStatusCode attendu = HttpStatusCode.OK)
    {
        var r = await appel;
        r.StatusCode.Should().Be(attendu, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task Attendre(Task<HttpResponseMessage> appel, HttpStatusCode attendu)
    {
        var r = await appel;
        r.StatusCode.Should().Be(attendu, await r.Content.ReadAsStringAsync());
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var aff = await Ok<AffectationDto>(Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible))), HttpStatusCode.Created);
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>Projet affecté jusqu'à S1 (a2 observateur) et modèle cohérent à une entité (identifiant et libellé).</summary>
    private async Task<(Guid Projet, Guid Modele, HttpClient Chef)> ModeleAsync(WebApplicationFactory<Program> f)
    {
        var p = (await Ok<ProjetDto>(Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet généré", _dev)), HttpStatusCode.Created)).Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        var chef = Client(f, "chefS");
        (await chef.PostAsJsonAsync($"/api/projets/{p}/membres", new AjouterMembreDto(Id("a2"), RoleDeProjet.Observateur))).StatusCode.Should().Be(HttpStatusCode.Created);

        var racine = $"/api/projets/{p}/modeles";
        var m = await Ok<ModeleDto>(chef.PostAsJsonAsync(racine, new SaisieModeleDto("Gestion", "Acme")), HttpStatusCode.Created);
        var mod = await Ok<ModuleDto>(chef.PostAsJsonAsync($"{racine}/{m.Id}/modules", new SaisieModuleDto("REF", "Référentiel", "ref", "Ref")), HttpStatusCode.Created);
        var url = $"{racine}/{m.Id}/entites";
        var e = await Ok<EntiteDto>(chef.PostAsJsonAsync(url, new SaisieEntiteDto(mod.Id, "client", "client", "clients")), HttpStatusCode.Created);
        await Ok<AttributDto>(chef.PostAsJsonAsync($"{url}/{e.Id}/attributs", new SaisieAttributDto("code", "code", TypeLogiqueDto.Texte, EstIdentifiant: true)),
            HttpStatusCode.Created);
        var lib = await Ok<AttributDto>(chef.PostAsJsonAsync($"{url}/{e.Id}/attributs", new SaisieAttributDto("libelle", "libelle", TypeLogiqueDto.Texte)),
            HttpStatusCode.Created);
        var courante = (await chef.GetFromJsonAsync<EntiteDto>($"{url}/{e.Id}"))!;
        await Ok<EntiteDto>(chef.PutAsJsonAsync($"{url}/{e.Id}",
            new SaisieEntiteDto(mod.Id, "client", "client", "clients", AttributLibelleId: lib.Id, Version: courante.Version)));
        return (p, m.Id, chef);
    }

    [Fact]
    public async Task Previsualiser_puis_appliquer_dans_le_dossier_du_modele_avec_perimetre_droits_et_execution_enregistree()
    {
        await using var f = Fabrique();
        var (p, m, chef) = await ModeleAsync(f);
        var url = $"/api/projets/{p}/modeles/{m}/generation";
        var aucun = new ApplicationRegenerationDto([]);
        var cible = Path.Combine(_espace, p.ToString("N"), m.ToString("N"));

        // Hors périmètre : 404, sans rien révéler ni écrire.
        var dehors = Client(f, "dir2");
        await Attendre(dehors.GetAsync($"{url}/previsualisation"), HttpStatusCode.NotFound);
        await Attendre(dehors.PostAsJsonAsync($"{url}/application", aucun), HttpStatusCode.NotFound);
        await Attendre(chef.GetAsync($"/api/projets/{p}/modeles/{Guid.CreateVersion7()}/generation/previsualisation"), HttpStatusCode.NotFound);

        // Observateur : prévisualise, n'applique pas (403).
        var observateur = Client(f, "a2");
        (await Ok<PrevisualisationRegenerationDto>(observateur.GetAsync($"{url}/previsualisation"))).Elements.Should().NotBeEmpty();
        await Attendre(observateur.PostAsJsonAsync($"{url}/application", aucun), HttpStatusCode.Forbidden);

        // Prévisualisation : tout est nouveau, diffs fournis, rien n'est écrit.
        var apercu = await Ok<PrevisualisationRegenerationDto>(chef.GetAsync($"{url}/previsualisation"));
        apercu.Elements.Should().NotBeEmpty().And.OnlyContain(e => e.Statut == StatutRegenerationDto.Nouveau && e.Diff!.StartsWith("--- /dev/null\n"));
        apercu.Rapport.Compteurs[StatutRegenerationDto.Nouveau].Should().Be(apercu.Elements.Count);
        (Directory.Exists(cible) ? Directory.EnumerateFiles(cible, "*", SearchOption.AllDirectories) : []).Should().BeEmpty();

        // Demande invalide : 400.
        await Attendre(chef.PostAsJsonAsync($"{url}/application", new ApplicationRegenerationDto([new string('a', 300)])), HttpStatusCode.BadRequest);

        // Application : fichiers écrits dans le dossier du modèle, exécution enregistrée.
        var rapport = await Ok<RapportRegenerationDto>(chef.PostAsJsonAsync($"{url}/application", aucun));
        rapport.Ecrits.Should().Equal(apercu.Elements.Select(e => e.Chemin));
        rapport.Refus.Should().BeEmpty();
        rapport.Ecrits.Should().OnlyContain(c => File.Exists(Path.Combine(cible, c)));
        File.Exists(Path.Combine(cible, ".generation", "manifeste.json")).Should().BeTrue();
        (await ScalarAsync($"SELECT statut || '|' || nb_fichiers || '|' || jsonb_array_length(rapport->'ecrits') || '|' || (lanceur_id = '{Id("chefS")}') " +
                           $"FROM modelisation.execution_generation WHERE modele_id = '{m}'"))
            .Should().Be($"SUCCES|{rapport.Ecrits.Count}|{rapport.Ecrits.Count}|true");

        // Modèle validé : régénération possible, rien ne change.
        await Executer($"UPDATE modelisation.modele_domaine SET statut = 'VALIDE' WHERE id = '{m}'");
        apercu = await Ok<PrevisualisationRegenerationDto>(chef.GetAsync($"{url}/previsualisation"));
        apercu.Elements.Should().OnlyContain(e => e.Statut == StatutRegenerationDto.Inchange || e.Statut == StatutRegenerationDto.IgnoreUneSeuleFois);
        (await Ok<RapportRegenerationDto>(chef.PostAsJsonAsync($"{url}/application", aucun))).Ecrits.Should().BeEmpty();
        (await ScalarAsync($"SELECT count(*) FROM modelisation.execution_generation WHERE modele_id = '{m}'")).Should().Be("2");
    }
}
