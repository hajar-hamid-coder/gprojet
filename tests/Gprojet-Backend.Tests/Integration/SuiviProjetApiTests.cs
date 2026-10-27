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
/// Jalons et registre RAID sur pg-test (P5-T05, H-078). D1 → V1 (chefV) → S1 (chefS ; a1, a2 ; delegS reçoit le droit d'affecter,
/// delegSans seulement celui de créer), S2 (chefS2 ; b1). Projets créés par le directeur, affectés à V1 puis S1 : EN_COURS.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class SuiviProjetApiTests(PgTestFixture pg) : IAsyncLifetime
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

    private async Task<JalonDto> CreerJalonAsync(WebApplicationFactory<Program> f, Guid p, SaisieJalonDto dto, string acteur = "chefS")
    {
        var r = await Client(f, acteur).PostAsJsonAsync(Url(p, "jalons"), dto);
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<JalonDto>())!;
    }

    private async Task<HttpStatusCode> StatutRaidAsync(WebApplicationFactory<Program> f, Guid p, string acteur, SaisieRaidDto dto) =>
        (await Client(f, acteur).PostAsJsonAsync(Url(p, "raid"), dto)).StatusCode;

    private static SaisieRaidDto Risque(Guid? responsable = null, short? proba = 4, short? impact = 3) =>
        new(TypeDeRaid.Risque, "Retard fournisseur", Probabilite: proba, Impact: impact, ResponsableId: responsable);

    [Fact]
    public async Task Risque_sans_probabilite_400_complet_criticite_calculee_action_sans_probabilite_201()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");

        (await chef.PostAsJsonAsync(Url(p, "raid"), Risque(proba: null))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync(Url(p, "raid"), Risque(impact: null))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync(Url(p, "raid"), Risque(proba: 6))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync(Url(p, "raid"), Risque(impact: 0))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync(Url(p, "raid"), new SaisieRaidDto(TypeDeRaid.Action, ""))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ScalarAsync($"SELECT count(*) FROM projet.element_raid WHERE projet_id = '{p}'")).Should().Be("0");

        var r = await chef.PostAsJsonAsync(Url(p, "raid"), Risque());
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var risque = (await r.Content.ReadFromJsonAsync<ElementRaidDto>())!;
        risque.Criticite.Should().Be(12);

        var ra = await chef.PostAsJsonAsync(Url(p, "raid"), new SaisieRaidDto(TypeDeRaid.Action, "Relancer le fournisseur"));
        ra.StatusCode.Should().Be(HttpStatusCode.Created, await ra.Content.ReadAsStringAsync());
        var action = (await ra.Content.ReadFromJsonAsync<ElementRaidDto>())!;
        (action.Probabilite, action.Criticite, action.Statut).Should().Be(((short?)null, (short?)null, StatutDeRaid.Ouvert));

        // Modification : la criticité suit ; un risque ne peut pas perdre sa probabilité.
        var maj = await chef.PutAsJsonAsync(Url(p, $"raid/{risque.Id}"), Risque(proba: 5, impact: 5) with { Statut = StatutDeRaid.EnCours });
        maj.StatusCode.Should().Be(HttpStatusCode.OK, await maj.Content.ReadAsStringAsync());
        (await maj.Content.ReadFromJsonAsync<ElementRaidDto>())!.Criticite.Should().Be(25);
        (await chef.PutAsJsonAsync(Url(p, $"raid/{risque.Id}"), Risque(proba: null))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PutAsJsonAsync(Url(p, $"raid/{Guid.NewGuid()}"), Risque())).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Filtres et tri par criticité décroissante.
        (await chef.GetFromJsonAsync<List<ElementRaidDto>>(Url(p, "raid")))!.Select(e => e.Id).Should().Equal(risque.Id, action.Id);
        (await chef.GetFromJsonAsync<List<ElementRaidDto>>(Url(p, "raid?type=Action")))!.Select(e => e.Id).Should().Equal(action.Id);
        (await chef.GetFromJsonAsync<List<ElementRaidDto>>(Url(p, "raid?statut=EnCours")))!.Select(e => e.Id).Should().Equal(risque.Id);

        // Suppression logique.
        (await chef.DeleteAsync(Url(p, $"raid/{action.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ScalarAsync($"SELECT est_supprime FROM projet.element_raid WHERE id = '{action.Id}'")).Should().Be("True");
        (await chef.GetFromJsonAsync<List<ElementRaidDto>>(Url(p, "raid")))!.Should().ContainSingle();
        (await chef.DeleteAsync(Url(p, $"raid/{action.Id}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Responsable_membre_du_projet_ou_chef_de_l_entite_sinon_422()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);

        (await StatutRaidAsync(f, p, "chefS", Risque(Id("a1")))).Should().Be(HttpStatusCode.Created); // membre
        (await StatutRaidAsync(f, p, "chefS", Risque(Id("a2")))).Should().Be(HttpStatusCode.Created); // observateur : membre du projet
        (await StatutRaidAsync(f, p, "chefS", Risque(Id("chefS")))).Should().Be(HttpStatusCode.Created); // chef de l'entité détentrice
        (await StatutRaidAsync(f, p, "chefS", Risque(Id("a3")))).Should().Be(HttpStatusCode.UnprocessableEntity); // pas dans l'équipe
        (await StatutRaidAsync(f, p, "chefS", Risque(Id("b1")))).Should().Be(HttpStatusCode.UnprocessableEntity); // autre service
        (await StatutRaidAsync(f, p, "chefS", Risque(Id("inactif")))).Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutRaidAsync(f, p, "chefS", Risque(Guid.NewGuid()))).Should().Be(HttpStatusCode.UnprocessableEntity); // inconnu
        (await ScalarAsync($"SELECT count(*) FROM projet.element_raid WHERE projet_id = '{p}'")).Should().Be("3");
    }

    [Fact]
    public async Task Jalon_depasse_non_atteint_est_en_retard_calcule_meme_sans_reecriture()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var chef = Client(f, "chefS");
        var hier = Aujourdhui.AddDays(-1);

        (await CreerJalonAsync(f, p, new("Livraison", Aujourdhui.AddDays(5)))).Statut.Should().Be(StatutDeJalon.AVenir);
        (await CreerJalonAsync(f, p, new("Aujourd'hui", Aujourdhui))).Statut.Should().Be(StatutDeJalon.AVenir);
        var retard = await CreerJalonAsync(f, p, new("Dépassé", hier));
        retard.Statut.Should().Be(StatutDeJalon.EnRetard);
        (await ScalarAsync($"SELECT statut FROM projet.jalon WHERE id = '{retard.Id}'")).Should().Be("EN_RETARD");

        // Un jalon qui s'est périmé depuis son enregistrement : la colonne dit A_VENIR, la lecture dit EN_RETARD.
        await Executer($"UPDATE projet.jalon SET statut = 'A_VENIR', date_prevue = '{hier:yyyy-MM-dd}' WHERE id = '{retard.Id}'");
        var lus = (await chef.GetFromJsonAsync<List<JalonDto>>(Url(p, "jalons")))!;
        lus.Single(j => j.Id == retard.Id).Statut.Should().Be(StatutDeJalon.EnRetard);
        lus.Select(j => j.DatePrevue).Should().BeInAscendingOrder();
        (await ScalarAsync($"SELECT statut FROM projet.jalon WHERE id = '{retard.Id}'")).Should().Be("A_VENIR"); // la lecture n'écrit pas

        // Atteint (date réelle), annulé, ou repoussé : la colonne est recalculée à chaque écriture.
        var atteint = await chef.PutAsJsonAsync(Url(p, $"jalons/{retard.Id}"), new SaisieJalonDto("Dépassé", hier, DateReelle: Aujourdhui));
        atteint.StatusCode.Should().Be(HttpStatusCode.OK, await atteint.Content.ReadAsStringAsync());
        (await atteint.Content.ReadFromJsonAsync<JalonDto>())!.Statut.Should().Be(StatutDeJalon.Atteint);
        (await ScalarAsync($"SELECT statut FROM projet.jalon WHERE id = '{retard.Id}'")).Should().Be("ATTEINT");
        var annule = await chef.PutAsJsonAsync(Url(p, $"jalons/{retard.Id}"), new SaisieJalonDto("Dépassé", hier, Annule: true));
        (await annule.Content.ReadFromJsonAsync<JalonDto>())!.Statut.Should().Be(StatutDeJalon.Annule);
        var repousse = await chef.PutAsJsonAsync(Url(p, $"jalons/{retard.Id}"), new SaisieJalonDto("Dépassé", Aujourdhui.AddDays(9)));
        (await repousse.Content.ReadFromJsonAsync<JalonDto>())!.Statut.Should().Be(StatutDeJalon.AVenir);

        // Un jalon atteint en retard reste ATTEINT à la création.
        (await CreerJalonAsync(f, p, new("Fait", hier, DateReelle: hier))).Statut.Should().Be(StatutDeJalon.Atteint);

        (await chef.PostAsJsonAsync(Url(p, "jalons"), new SaisieJalonDto("", Aujourdhui))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.DeleteAsync(Url(p, $"jalons/{retard.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ScalarAsync($"SELECT est_supprime FROM projet.jalon WHERE id = '{retard.Id}'")).Should().Be("True");
        (await chef.DeleteAsync(Url(p, $"jalons/{retard.Id}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Phase_du_projet_acceptee_phase_d_un_autre_projet_422()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var autre = await ProjetEnCoursAsync(f);
        var phase = Guid.Parse((await ScalarAsync($"SELECT id FROM planif.phase WHERE projet_id = '{p}' AND NOT est_supprime ORDER BY ordre LIMIT 1"))!);
        var phaseAutre = Guid.Parse((await ScalarAsync($"SELECT id FROM planif.phase WHERE projet_id = '{autre}' AND NOT est_supprime ORDER BY ordre LIMIT 1"))!);

        (await CreerJalonAsync(f, p, new("Fin de phase", Aujourdhui.AddDays(3), phase))).PhaseId.Should().Be(phase);
        var r = await Client(f, "chefS").PostAsJsonAsync(Url(p, "jalons"), new SaisieJalonDto("Mauvaise phase", Aujourdhui, phaseAutre));
        r.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await Client(f, "chefS").PostAsJsonAsync(Url(p, "jalons"), new SaisieJalonDto("Phase inconnue", Aujourdhui, Guid.NewGuid()))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ScalarAsync($"SELECT count(*) FROM projet.jalon WHERE projet_id = '{p}'")).Should().Be("1");
    }

    [Fact]
    public async Task Lecture_dans_le_perimetre_ecriture_reservee_aux_acteurs_du_projet()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var jalon = await CreerJalonAsync(f, p, new("Recette", Aujourdhui.AddDays(20)));
        var saisie = new SaisieJalonDto("Jalon", Aujourdhui.AddDays(2));

        // Hors périmètre : 404 en lecture comme en écriture ; projet inexistant aussi.
        (await Client(f, "chefS2").GetAsync(Url(p, "jalons"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS2").GetAsync(Url(p, "raid"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS2").PostAsJsonAsync(Url(p, "jalons"), saisie)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS2").DeleteAsync(Url(p, $"jalons/{jalon.Id}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS").GetAsync(Url(Guid.NewGuid(), "jalons"))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Tout utilisateur qui voit le projet lit.
        foreach (var lecteur in new[] { "dir", "chefV", "a1", "a2" })
        {
            (await Client(f, lecteur).GetAsync(Url(p, "jalons"))).StatusCode.Should().Be(HttpStatusCode.OK, lecteur);
            (await Client(f, lecteur).GetAsync(Url(p, "raid"))).StatusCode.Should().Be(HttpStatusCode.OK, lecteur);
        }

        // Simple agent du service hors équipe : le projet est hors de son périmètre.
        (await Client(f, "a3").GetAsync(Url(p, "jalons"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "a3").PostAsJsonAsync(Url(p, "jalons"), saisie)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Écriture : observateur, directeur, chef de division, délégataire sans le droit : 403.
        foreach (var acteur in new[] { "a2", "dir", "chefV", "delegSans" })
        {
            (await Client(f, acteur).PostAsJsonAsync(Url(p, "jalons"), saisie)).StatusCode.Should().Be(HttpStatusCode.Forbidden, acteur);
            (await Client(f, acteur).PutAsJsonAsync(Url(p, $"jalons/{jalon.Id}"), saisie)).StatusCode.Should().Be(HttpStatusCode.Forbidden, acteur);
            (await Client(f, acteur).DeleteAsync(Url(p, $"jalons/{jalon.Id}"))).StatusCode.Should().Be(HttpStatusCode.Forbidden, acteur);
            (await StatutRaidAsync(f, p, acteur, Risque())).Should().Be(HttpStatusCode.Forbidden, acteur);
        }

        // Membre, délégataire du droit d'affecter, chef du service : autorisés ; chef de projet aussi.
        foreach (var acteur in new[] { "a1", "delegS", "chefS" })
        {
            (await Client(f, acteur).PostAsJsonAsync(Url(p, "jalons"), saisie)).StatusCode.Should().Be(HttpStatusCode.Created, acteur);
            (await StatutRaidAsync(f, p, acteur, Risque())).Should().Be(HttpStatusCode.Created, acteur);
        }

        (await Client(f, "chefS").PutAsJsonAsync(Url(p, "chef-projet"), new DesignerChefProjetDto(Id("a1")))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "a1").PutAsJsonAsync(Url(p, $"jalons/{jalon.Id}"), saisie)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Projet_cloture_en_lecture_seule_422()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f);
        var jalon = await CreerJalonAsync(f, p, new("Recette", Aujourdhui.AddDays(20)));
        await Executer($"UPDATE projet.projet SET statut = 'CLOTURE' WHERE id = '{p}'");

        var chef = Client(f, "chefS");
        (await chef.GetAsync(Url(p, "jalons"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await chef.PostAsJsonAsync(Url(p, "jalons"), new SaisieJalonDto("Autre", Aujourdhui))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await chef.DeleteAsync(Url(p, $"jalons/{jalon.Id}"))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatutRaidAsync(f, p, "chefS", Risque())).Should().Be(HttpStatusCode.UnprocessableEntity);

        await Executer($"UPDATE projet.projet SET statut = 'ARCHIVE' WHERE id = '{p}'");
        (await StatutRaidAsync(f, p, "chefS", Risque())).Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task La_lecture_du_projet_expose_les_indicateurs_PeutEcrireSuivi_et_PeutGererEquipe()
    {
        await using var f = Fabrique();
        var p = await ProjetEnCoursAsync(f); // a1 membre, a2 observateur, chefS non membre

        async Task<(bool Suivi, bool Equipe)> LireAsync(string agent)
        {
            var r = await Client(f, agent).GetAsync($"/api/projets/{p}");
            r.StatusCode.Should().Be(HttpStatusCode.OK, agent);
            var dto = (await r.Content.ReadFromJsonAsync<ProjetDto>())!;
            return (dto.PeutEcrireSuivi, dto.PeutGererEquipe);
        }

        (await LireAsync("chefS")).Should().Be((true, true));       // chef du service porteur, non membre
        (await LireAsync("chefV")).Should().Be((false, false));     // chef de division
        (await LireAsync("a1")).Should().Be((true, false));         // membre actif
        (await LireAsync("a2")).Should().Be((false, false));        // observateur

        await Executer($"UPDATE projet.projet SET statut = 'CLOTURE' WHERE id = '{p}'");
        (await LireAsync("chefS")).Should().Be((false, false));
        (await LireAsync("a1")).Should().Be((false, false));
    }
}
