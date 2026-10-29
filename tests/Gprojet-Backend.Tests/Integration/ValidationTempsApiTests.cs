using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Circuit de validation des temps (P7-T04, H-118) sur pg-test. D1 (dir) > V1 (chefV) > S1 (chefS ; a1, deleg), S2 (chefS2) ;
/// D2 (dir2) > V2 (chefV2) > S3 (chefS3 ; a3). L'agent m est muté de S1 vers S2 entre la semaine A et la semaine B.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ValidationTempsApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private const string Saisies = "/api/temps/saisies";
    private const string Validations = "/api/temps/validations";
    private static readonly DateOnly A = LundiDe(new DateOnly(2090, 3, 1));
    private static readonly DateOnly B = A.AddDays(14);
    private static readonly string[] Concurrents = ["chefS", "chefS", "chefV", "dir", "chefS", "chefV"];
    private readonly HorlogeFactice _horloge = new() { Maintenant = new DateTimeOffset(2090, 4, 2, 10, 0, 0, TimeSpan.Zero) };
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _catX;
    private Guid _catY;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private static DateOnly LundiDe(DateOnly j) => j.AddDays(-(((int)j.DayOfWeek + 6) % 7));

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "chefS2", "a1", "deleg", "m", "dir2", "chefV2", "chefS3", "a3"];
        foreach (var k in agents.Concat(["D1", "V1", "S1", "S2", "D2", "V2", "S3"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, N("D1"), "dir"),
            ("V1", "DIVISION", "D1", $"{N("D1")}.{N("V1")}", "chefV"),
            ("S1", "SERVICE", "V1", $"{N("D1")}.{N("V1")}.{N("S1")}", "chefS"),
            ("S2", "SERVICE", "V1", $"{N("D1")}.{N("V1")}.{N("S2")}", "chefS2"),
            ("D2", "DIRECTION", null, N("D2"), "dir2"),
            ("V2", "DIVISION", "D2", $"{N("D2")}.{N("V2")}", "chefV2"),
            ("S3", "SERVICE", "V2", $"{N("D2")}.{N("V2")}.{N("S3")}", "chefS3"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["a1"] = rattachement["deleg"] = "S1";
        rattachement["m"] = "S2";
        rattachement["a3"] = "S3";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n"));
        sql += string.Concat(agents.Where(a => a != "m").Select(a =>
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '2089-01-01');\n"));
        // Mutation de m le jeudi de la semaine A+7 : semaine A sous S1, semaine B sous S2.
        sql += $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut, date_fin) VALUES ('{Id("m")}', '{Id("S1")}', '2089-01-01', '{A.AddDays(9):yyyy-MM-dd}');\n";
        sql += $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id("m")}', '{Id("S2")}', '{A.AddDays(10):yyyy-MM-dd}');\n";
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        _catX = Guid.CreateVersion7();
        _catY = Guid.CreateVersion7();
        sql += $"INSERT INTO temps.categorie_activite (id, code, libelle, est_projet, actif) VALUES ('{_catX}', 'X{_sfx}', 'Cat X {_sfx}', false, true), ('{_catY}', 'Y{_sfx}', 'Cat Y {_sfx}', false, true);\n";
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

    private async Task<SaisieTempsDto> SaisirAsync(HttpClient c, DateOnly jour, decimal h, Guid? categorie = null)
    {
        var r = await c.PostAsJsonAsync(Saisies, new SaisirTempsDto(jour, h, categorie ?? _catX, null, null, null, 0));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<SaisieTempsDto>())!;
    }

    private static async Task<FeuilleTempsDto> SoumettreAsync(HttpClient c, DateOnly semaine)
    {
        var r = await c.PostAsync($"/api/temps/feuilles/{semaine:yyyy-MM-dd}/soumission", null);
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        var feuille = (await r.Content.ReadFromJsonAsync<FeuilleTempsDto>())!;
        feuille.Statut.Should().Be(StatutDeFeuilleTemps.Soumise);
        return feuille;
    }

    /// <summary>Saisie puis soumission de la semaine ; renvoie l'id de la feuille.</summary>
    private async Task<Guid> SoumiseAsync(HttpClient c, DateOnly semaine, decimal h = 2m, Guid? categorie = null)
    {
        await SaisirAsync(c, semaine.AddDays(1), h, categorie);
        return (await SoumettreAsync(c, semaine)).Id!.Value;
    }

    private static Task<HttpResponseMessage> DeciderAsync(HttpClient c, Guid feuille, bool valider, string? motif = null) =>
        c.PostAsJsonAsync($"{Validations}/{feuille}/decision", new DeciderFeuilleTempsDto(valider, motif));

    private static async Task<HttpStatusCode> StatutAsync(Task<HttpResponseMessage> appel) => (await appel).StatusCode;

    private Task<string?> Colonne(Guid feuille, string colonne) => ScalarAsync($"SELECT {colonne}::text FROM temps.feuille_temps WHERE id = '{feuille}'");

    [Fact]
    public async Task Agent_mute_semaine_anterieure_validee_par_l_ancien_chef_posterieure_par_le_nouveau()
    {
        await using var f = Fabrique();
        var m = Client(f, "m");
        var (chefS, chefS2) = (Client(f, "chefS"), Client(f, "chefS2"));
        var fa = await SoumiseAsync(m, A);
        var fb = await SoumiseAsync(m, B);

        (await Colonne(fa, "valideur_id")).Should().Be(Id("chefS").ToString());
        (await Colonne(fb, "valideur_id")).Should().Be(Id("chefS2").ToString());
        (await chefS.GetFromJsonAsync<List<FeuilleAValiderDto>>(Validations))!.Select(x => x.Id).Should().Contain(fa).And.NotContain(fb);
        (await chefS2.GetFromJsonAsync<List<FeuilleAValiderDto>>(Validations))!.Select(x => x.Id).Should().Contain(fb).And.NotContain(fa);

        // Le nouveau chef n'a aucun droit sur la semaine antérieure (et réciproquement) : 404 sans fuite d'existence.
        (await StatutAsync(DeciderAsync(chefS2, fa, true))).Should().Be(HttpStatusCode.NotFound);
        (await StatutAsync(chefS2.GetAsync($"{Validations}/{fa}"))).Should().Be(HttpStatusCode.NotFound);
        (await StatutAsync(DeciderAsync(chefS, fb, true))).Should().Be(HttpStatusCode.NotFound);

        (await StatutAsync(DeciderAsync(chefS, fa, true))).Should().Be(HttpStatusCode.NoContent);
        (await StatutAsync(DeciderAsync(chefS2, fb, true))).Should().Be(HttpStatusCode.NoContent);
        (await Colonne(fa, "statut")).Should().Be("VALIDEE");
        (await Colonne(fa, "modifie_par")).Should().Be(Id("chefS").ToString());
        (await Colonne(fb, "statut")).Should().Be("VALIDEE");
        (await Colonne(fb, "(date_validation IS NOT NULL)")).Should().Be("true");
    }

    [Fact]
    public async Task Rejet_sans_motif_400_rejet_motive_puis_correction_et_resoumission()
    {
        await using var f = Fabrique();
        var a1 = Client(f, "a1");
        var chefS = Client(f, "chefS");
        var fa = await SoumiseAsync(a1, A);

        (await StatutAsync(DeciderAsync(chefS, fa, false))).Should().Be(HttpStatusCode.BadRequest);
        (await StatutAsync(DeciderAsync(chefS, fa, false, "   "))).Should().Be(HttpStatusCode.BadRequest);
        (await Colonne(fa, "statut")).Should().Be("SOUMISE");

        (await StatutAsync(DeciderAsync(chefS, fa, false, "Lundi manquant"))).Should().Be(HttpStatusCode.NoContent);
        var rejetee = (await a1.GetFromJsonAsync<FeuilleTempsDto>($"/api/temps/feuilles/{A:yyyy-MM-dd}"))!;
        rejetee.Statut.Should().Be(StatutDeFeuilleTemps.Rejetee);
        rejetee.MotifRejet.Should().Be("Lundi manquant");

        await SaisirAsync(a1, A, 3m); // REJETEE reste modifiable
        await SoumettreAsync(a1, A);
        (await StatutAsync(DeciderAsync(chefS, fa, true))).Should().Be(HttpStatusCode.NoContent);
        (await Colonne(fa, "(motif_rejet IS NULL)")).Should().Be("true");
        (await StatutAsync(a1.PostAsync($"/api/temps/feuilles/{A:yyyy-MM-dd}/soumission", null))).Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Tiers_non_habilite_refuse_sans_fuite_et_auto_validation_refusee()
    {
        await using var f = Fabrique();
        var fa = await SoumiseAsync(Client(f, "a1"), A);

        foreach (var tiers in new[] { "deleg", "chefS2", "chefV2", "dir2", "a3" })
        {
            (await StatutAsync(DeciderAsync(Client(f, tiers), fa, true))).Should().Be(HttpStatusCode.NotFound, tiers);
            (await Client(f, tiers).GetFromJsonAsync<List<FeuilleAValiderDto>>(Validations))!.Should().NotContain(x => x.Id == fa, tiers);
        }

        (await StatutAsync(DeciderAsync(Client(f, "chefS"), Guid.CreateVersion7(), true))).Should().Be(HttpStatusCode.NotFound);
        (await StatutAsync(DeciderAsync(Client(f, "a1"), fa, true))).Should().Be(HttpStatusCode.Forbidden);

        // Feuille du chef de service : valideur attendu = chef de division ; le chef ne la valide pas lui-même.
        var chefS = Client(f, "chefS");
        var propre = await SoumiseAsync(chefS, A);
        (await Colonne(propre, "valideur_id")).Should().Be(Id("chefV").ToString());
        (await chefS.GetFromJsonAsync<List<FeuilleAValiderDto>>(Validations))!.Should().NotContain(x => x.Id == propre);
        (await StatutAsync(DeciderAsync(chefS, propre, true))).Should().Be(HttpStatusCode.Forbidden);
        (await StatutAsync(DeciderAsync(Client(f, "chefV"), propre, true))).Should().Be(HttpStatusCode.NoContent);
        (await Colonne(fa, "statut")).Should().Be("SOUMISE");
    }

    [Fact]
    public async Task Delegataire_valide_en_l_absence_du_chef_et_l_acteur_reel_est_trace()
    {
        await using var f = Fabrique();
        var fa = await SoumiseAsync(Client(f, "a1"), A);
        var jour = _horloge.Aujourdhui;
        await Executer($"""
            INSERT INTO org.absence (agent_id, date_debut, date_fin, type) VALUES ('{Id("chefS")}', '{jour:yyyy-MM-dd}', '{jour.AddDays(5):yyyy-MM-dd}', 'CONGE');
            INSERT INTO org.delegation (delegant_id, delegataire_id, entite_id, date_debut, date_fin, peut_valider)
            VALUES ('{Id("chefS")}', '{Id("deleg")}', '{Id("S1")}', '{jour:yyyy-MM-dd}', '{jour.AddDays(5):yyyy-MM-dd}', true);
            """);
        var deleg = Client(f, "deleg");

        (await deleg.GetFromJsonAsync<List<FeuilleAValiderDto>>(Validations))!.Select(x => x.Id).Should().Contain(fa);
        (await deleg.GetFromJsonAsync<FeuilleTempsDto>($"{Validations}/{fa}"))!.Saisies.Should().ContainSingle();
        (await StatutAsync(DeciderAsync(deleg, fa, true))).Should().Be(HttpStatusCode.NoContent);
        (await Colonne(fa, "statut")).Should().Be("VALIDEE");
        (await Colonne(fa, "valideur_id")).Should().Be(Id("chefS").ToString()); // valideur attendu, figé à la soumission
        (await Colonne(fa, "modifie_par")).Should().Be(Id("deleg").ToString()); // acteur réel
        (await ScalarAsync($"SELECT count(*) FROM commun.historique WHERE cible_id = '{fa}' AND champ = 'statut' AND nouvelle_valeur = 'VALIDEE' AND agent_id = '{Id("deleg")}'"))
            .Should().Be("1");

        // Délégation sans le droit de validation : aucun droit.
        var fb = await SoumiseAsync(Client(f, "a1"), B);
        await Executer($"UPDATE org.delegation SET peut_valider = false WHERE delegataire_id = '{Id("deleg")}'");
        (await StatutAsync(DeciderAsync(deleg, fb, true))).Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Soumission_d_une_feuille_vide_refusee()
    {
        await using var f = Fabrique();
        var a1 = Client(f, "a1");

        (await StatutAsync(a1.PostAsync($"/api/temps/feuilles/{A:yyyy-MM-dd}/soumission", null))).Should().Be(HttpStatusCode.UnprocessableEntity);
        var s = await SaisirAsync(a1, A, 1m);
        (await StatutAsync(a1.DeleteAsync($"{Saisies}/{s.Id}"))).Should().Be(HttpStatusCode.NoContent);
        (await StatutAsync(a1.PostAsync($"/api/temps/feuilles/{A:yyyy-MM-dd}/soumission", null))).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ScalarAsync($"SELECT statut FROM temps.feuille_temps WHERE agent_id = '{Id("a1")}'")).Should().Be("BROUILLON");
    }

    [Fact]
    public async Task Double_validation_concurrente_une_seule_reussit()
    {
        await using var f = Fabrique();
        var fa = await SoumiseAsync(Client(f, "a1"), A);
        var clients = Concurrents.Select(a => Client(f, a)).ToArray();

        var codes = await Task.WhenAll(clients.Select((c, i) => StatutAsync(DeciderAsync(c, fa, i % 2 == 0, "motif"))));

        codes.Count(x => x == HttpStatusCode.NoContent).Should().Be(1);
        codes.Count(x => x == HttpStatusCode.Conflict).Should().Be(clients.Length - 1);
        (await ScalarAsync($"SELECT count(*) FROM commun.historique WHERE cible_id = '{fa}' AND champ = 'statut' AND ancienne_valeur = 'SOUMISE'")).Should().Be("1");
    }

    [Fact]
    public async Task Consolidation_chiffres_exacts_et_limitee_au_perimetre_puis_verrouillage_de_periode()
    {
        await using var f = Fabrique();
        var (a1, m, a3) = (Client(f, "a1"), Client(f, "m"), Client(f, "a3"));
        await SaisirAsync(a1, A, 3m, _catX);
        await SaisirAsync(a1, A.AddDays(2), 1.5m, _catY);
        var fa1 = await SoumiseAsync(a1, A, 0.5m, _catY);           // a1 : X 3 h, Y 2 h
        var fm = await SoumiseAsync(m, A, 4m, _catX);              // m (muté depuis) : X 4 h sous S1
        var fa3 = await SoumiseAsync(a3, A, 5m, _catX);            // autre branche
        await SoumiseAsync(a1, B, 7m, _catX);                      // soumise, non validée : exclue
        foreach (var (valideur, feuille) in new[] { ("chefS", fa1), ("chefS", fm), ("chefS3", fa3) })
        {
            (await StatutAsync(DeciderAsync(Client(f, valideur), feuille, true))).Should().Be(HttpStatusCode.NoContent);
        }

        var url = $"/api/temps/consolidation?debut={A:yyyy-MM-dd}&fin={B.AddDays(6):yyyy-MM-dd}";
        var lignes = (await Client(f, "chefV").GetFromJsonAsync<List<LigneConsolidationTempsDto>>(url))!;
        lignes.Select(l => (l.AgentId, l.EntiteId, l.CategorieId, l.Heures)).Should().BeEquivalentTo(new[]
        {
            (Id("a1"), Id("S1"), _catX, 3m),
            (Id("a1"), Id("S1"), _catY, 2m),
            (Id("m"), Id("S1"), _catX, 4m),
        });
        (await Client(f, "dir").GetFromJsonAsync<List<LigneConsolidationTempsDto>>(url))!.Sum(l => l.Heures).Should().Be(9m);
        (await Client(f, "chefV2").GetFromJsonAsync<List<LigneConsolidationTempsDto>>(url))!.Should().ContainSingle()
            .Which.Should().Match<LigneConsolidationTempsDto>(l => l.AgentId == Id("a3") && l.Heures == 5m);
        (await StatutAsync(Client(f, "chefS").GetAsync(url))).Should().Be(HttpStatusCode.Forbidden);
        (await StatutAsync(Client(f, "chefV").GetAsync($"/api/temps/consolidation?debut={B:yyyy-MM-dd}&fin={A:yyyy-MM-dd}"))).Should().Be(HttpStatusCode.BadRequest);

        // Verrouillage : chef de service refusé ; semaine partiellement couverte non verrouillée ; puis semaine A sous V1 seulement.
        var chefV = Client(f, "chefV");
        (await StatutAsync(Client(f, "chefS").PostAsJsonAsync("/api/temps/verrouillages", new VerrouillerPeriodeDto(A, A.AddDays(6))))).Should().Be(HttpStatusCode.Forbidden);
        (await (await chefV.PostAsJsonAsync("/api/temps/verrouillages", new VerrouillerPeriodeDto(A.AddDays(1), B.AddDays(6))))
            .Content.ReadFromJsonAsync<ResultatVerrouillageDto>())!.FeuillesVerrouillees.Should().Be(0);
        (await (await chefV.PostAsJsonAsync("/api/temps/verrouillages", new VerrouillerPeriodeDto(A, A.AddDays(6))))
            .Content.ReadFromJsonAsync<ResultatVerrouillageDto>())!.FeuillesVerrouillees.Should().Be(2);
        (await Colonne(fa1, "statut")).Should().Be("VERROUILLEE");
        (await Colonne(fm, "statut")).Should().Be("VERROUILLEE");
        (await Colonne(fa3, "statut")).Should().Be("VALIDEE");
        (await Client(f, "chefV").GetFromJsonAsync<List<LigneConsolidationTempsDto>>(url))!.Sum(l => l.Heures).Should().Be(9m);

        // Période verrouillée : toute modification refusée.
        var verrouillee = (await a1.GetFromJsonAsync<FeuilleTempsDto>($"/api/temps/feuilles/{A:yyyy-MM-dd}"))!;
        verrouillee.Statut.Should().Be(StatutDeFeuilleTemps.Verrouillee);
        var s = verrouillee.Saisies[0];
        (await StatutAsync(a1.PostAsJsonAsync(Saisies, new SaisirTempsDto(A, 1m, _catX, null, null, null, 0)))).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(a1.PutAsJsonAsync($"{Saisies}/{s.Id}", new SaisirTempsDto(s.DateSaisie, 1m, _catX, null, null, null, s.Version)))).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(a1.DeleteAsync($"{Saisies}/{s.Id}"))).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(a1.PostAsync($"/api/temps/feuilles/{A:yyyy-MM-dd}/soumission", null))).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutAsync(DeciderAsync(Client(f, "chefS"), fa1, false, "trop tard"))).Should().Be(HttpStatusCode.Conflict);
        (await (await chefV.PostAsJsonAsync("/api/temps/verrouillages", new VerrouillerPeriodeDto(A, A.AddDays(6))))
            .Content.ReadFromJsonAsync<ResultatVerrouillageDto>())!.FeuillesVerrouillees.Should().Be(0);
    }
}
