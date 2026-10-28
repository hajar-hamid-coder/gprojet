using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Démarrage et validation de fin de phase sur pg-test (P6-T03, H-093). D1 (dir) → V1 (chefV) → S1 (chefS ; a1 membre du projet,
/// delegVal reçoit le droit de valider sur S1). Projet créé par dir, affecté à V1 puis S1 : EN_COURS.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ValidationPhaseApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private const string ParametreDivision = "phase.validation_chef_division";
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private WebApplicationFactory<Program> _f = null!;
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private string Chemin(params string[] cles) => string.Join('.', cles.Select(c => Id(c).ToString("N")));

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "a1", "delegVal"];
        foreach (var k in agents.Concat(["D1", "V1", "S1"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, Chemin("D1"), "dir"),
            ("V1", "DIVISION", "D1", Chemin("D1", "V1"), "chefV"),
            ("S1", "SERVICE", "V1", Chemin("D1", "V1", "S1"), "chefS"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["a1"] = "S1";
        rattachement["delegVal"] = "S1";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Jour(-30)}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        sql += $"INSERT INTO org.delegation (delegant_id, delegataire_id, entite_id, date_debut, date_fin, peut_valider) VALUES ('{Id("chefS")}', '{Id("delegVal")}', '{Id("S1")}', '{Jour(-2)}', '{Jour(10)}', true);";
        await Executer(sql);
        _dev = Guid.Parse((await ScalarAsync("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime"))!);
        _f = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        });
    }

    public async Task DisposeAsync() => await _f.DisposeAsync();

    private static string Jour(int decalage) => Aujourdhui.AddDays(decalage).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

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

    private HttpClient Client(string agent)
    {
        var c = _f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private async Task<Guid> ProjetEnCoursAsync()
    {
        var r = await Client("dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet gate", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter("dir", p, "V1", "chefV");
        await Affecter("chefV", p, "S1", "chefS");
        (await Client("chefS").PostAsJsonAsync($"/api/projets/{p}/membres", new AjouterMembreDto(Id("a1")))).StatusCode.Should().Be(HttpStatusCode.Created);
        await Executer($"UPDATE planif.phase SET est_supprime = true WHERE projet_id = '{p}'");
        return p;
    }

    private async Task Affecter(string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<Guid> CreerPhaseAsync(Guid p, SaisiePhaseDto saisie)
    {
        var r = await Client("a1").PostAsJsonAsync($"/api/projets/{p}/phases", saisie);
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<PhaseDto>())!.Id;
    }

    private static string Url(Guid p, Guid phase, string action) => $"/api/projets/{p}/phases/{phase}/{action}";

    private Task<HttpResponseMessage> Demarrer(string acteur, Guid p, Guid phase) => Client(acteur).PostAsync(Url(p, phase, "demarrage"), null);

    private async Task<ValidationPhaseDto> SoumettreAsync(string acteur, Guid p, Guid phase)
    {
        var r = await Client(acteur).PostAsync(Url(p, phase, "soumission"), null);
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<ValidationPhaseDto>())!;
    }

    private Task<HttpResponseMessage> Decider(string acteur, Guid p, Guid phase, bool approuver, string? commentaire = null) =>
        Client(acteur).PostAsJsonAsync(Url(p, phase, "decision"), new DeciderValidationPhaseDto(approuver, commentaire));

    private async Task<StatutDePhase> StatutAsync(Guid p, Guid phase) =>
        (await Client("a1").GetFromJsonAsync<List<PhaseDto>>($"/api/projets/{p}/phases"))!.Single(x => x.Id == phase).Statut;

    private async Task<(Guid P, Guid N, Guid N1)> DeuxPhasesAsync(SaisiePhaseDto suivante)
    {
        var p = await ProjetEnCoursAsync();
        var n = await CreerPhaseAsync(p, new SaisiePhaseDto("N"));
        var n1 = await CreerPhaseAsync(p, suivante);
        (await Demarrer("a1", p, n)).StatusCode.Should().Be(HttpStatusCode.OK);
        return (p, n, n1);
    }

    [Fact]
    public async Task Sequentiel_N1_ne_demarre_pas_tant_que_N_n_est_pas_validee()
    {
        var (p, n, n1) = await DeuxPhasesAsync(new SaisiePhaseDto("N+1"));

        (await Demarrer("a1", p, n1)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "N est seulement EN_COURS");
        var tour1 = await SoumettreAsync("a1", p, n);
        tour1.Should().Match<ValidationPhaseDto>(v => v.Tour == 1 && v.OrdreNiveau == 1 && v.ValideurId == Id("chefS") && v.Decision == DecisionDeValidation.EnAttente);
        (await StatutAsync(p, n)).Should().Be(StatutDePhase.EnValidation);
        (await Demarrer("a1", p, n1)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "N est EN_VALIDATION, pas VALIDEE");

        var r = await Decider("chefS", p, n, true);
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        (await StatutAsync(p, n)).Should().Be(StatutDePhase.Validee);

        var d = await Demarrer("a1", p, n1);
        d.StatusCode.Should().Be(HttpStatusCode.OK, await d.Content.ReadAsStringAsync());
        (await d.Content.ReadFromJsonAsync<PhaseDto>())!.Statut.Should().Be(StatutDePhase.EnCours);
        (await Demarrer("a1", p, n1)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "déjà démarrée");
    }

    [Fact]
    public async Task Chevauchement_50_N1_demarre_quand_N_atteint_60_pourcent()
    {
        var (p, n, n1) = await DeuxPhasesAsync(new SaisiePhaseDto("N+1", ModeEnchainement: ModeEnchainementPhase.Chevauchement, PctMinChevauchement: 50m));

        await Executer($"UPDATE planif.phase SET avancement_pct = 40 WHERE id = '{n}'");
        (await Demarrer("a1", p, n1)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "40 % < 50 %");

        await Executer($"UPDATE planif.phase SET avancement_pct = 60 WHERE id = '{n}'");
        var d = await Demarrer("a1", p, n1);
        d.StatusCode.Should().Be(HttpStatusCode.OK, await d.Content.ReadAsStringAsync());
        (await StatutAsync(p, n)).Should().Be(StatutDePhase.EnCours, "le chevauchement ne valide pas N");
    }

    [Fact]
    public async Task Parallele_N1_demarre_sans_condition_et_A_VENIR_ne_se_soumet_pas()
    {
        var p = await ProjetEnCoursAsync();
        var n = await CreerPhaseAsync(p, new SaisiePhaseDto("N"));
        var n1 = await CreerPhaseAsync(p, new SaisiePhaseDto("N+1", ModeEnchainement: ModeEnchainementPhase.Parallele));

        (await Client("a1").PostAsync(Url(p, n, "soumission"), null)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "N est A_VENIR");
        (await Demarrer("a1", p, n1)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Rejet_motive_ouvre_le_tour_2_sans_perdre_le_tour_1()
    {
        var (p, n, _) = await DeuxPhasesAsync(new SaisiePhaseDto("N+1"));
        await SoumettreAsync("a1", p, n);

        (await Decider("chefS", p, n, false)).StatusCode.Should().Be(HttpStatusCode.BadRequest, "un rejet doit être motivé");
        (await Decider("chefS", p, n, false, "Livrables incomplets")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await StatutAsync(p, n)).Should().Be(StatutDePhase.EnCours);
        (await Client("chefS").PostAsJsonAsync(Url(p, n, "decision"), new DeciderValidationPhaseDto(true))).StatusCode
            .Should().Be(HttpStatusCode.UnprocessableEntity, "plus rien à décider après le rejet");

        var tour2 = await SoumettreAsync("a1", p, n);
        tour2.Tour.Should().Be(2);

        var historique = (await Client("a1").GetFromJsonAsync<List<ValidationPhaseDto>>(Url(p, n, "validations")))!;
        historique.Should().HaveCount(2);
        historique[0].Should().Match<ValidationPhaseDto>(v => v.Tour == 1 && v.Decision == DecisionDeValidation.Rejetee
            && v.Commentaire == "Livrables incomplets" && v.DateDecision != null);
        historique[1].Should().Match<ValidationPhaseDto>(v => v.Tour == 2 && v.OrdreNiveau == 1 && v.Decision == DecisionDeValidation.EnAttente);

        (await Decider("chefS", p, n, true)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await StatutAsync(p, n)).Should().Be(StatutDePhase.Validee);
        (await ScalarAsync($"SELECT count(*) FROM planif.validation_phase WHERE phase_id = '{n}'")).Should().Be("2");
    }

    [Fact]
    public async Task Circuit_deux_niveaux_service_puis_division_avec_delegation_et_droits()
    {
        await Executer($"INSERT INTO commun.parametre (cle, valeur, type_valeur) VALUES ('{ParametreDivision}', 'true', 'BOOLEEN')");
        try
        {
            var (p, n, _) = await DeuxPhasesAsync(new SaisiePhaseDto("N+1"));
            await SoumettreAsync("a1", p, n);

            (await Decider("a1", p, n, true)).StatusCode.Should().Be(HttpStatusCode.Forbidden, "un membre ne valide pas");
            var r = await Decider("delegVal", p, n, true);
            r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
            (await StatutAsync(p, n)).Should().Be(StatutDePhase.EnValidation, "le chef de division doit encore valider");

            var historique = (await Client("a1").GetFromJsonAsync<List<ValidationPhaseDto>>(Url(p, n, "validations")))!;
            historique.Select(v => $"{v.Tour}.{v.OrdreNiveau} {v.Decision} {v.ValideurId}").Should().Equal(
                $"1.1 Approuvee {Id("chefS")}",
                $"1.2 EnAttente {Id("chefV")}");

            (await Decider("chefS", p, n, true)).StatusCode.Should().Be(HttpStatusCode.Forbidden, "le chef de service ne décide pas du niveau division");
            (await Decider("delegVal", p, n, true)).StatusCode.Should().Be(HttpStatusCode.Forbidden, "délégation limitée à S1");
            (await Decider("chefV", p, n, true)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await StatutAsync(p, n)).Should().Be(StatutDePhase.Validee);
        }
        finally
        {
            await Executer($"DELETE FROM commun.parametre WHERE cle = '{ParametreDivision}'");
        }
    }

    [Fact]
    public async Task Le_soumetteur_ne_valide_pas_sa_propre_soumission_un_chef_au_dessus_peut()
    {
        var (p, n, _) = await DeuxPhasesAsync(new SaisiePhaseDto("N+1"));
        await SoumettreAsync("chefS", p, n);

        (await Decider("chefS", p, n, true)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Decider("chefV", p, n, true)).StatusCode.Should().Be(HttpStatusCode.OK, "un chef au-dessus du service peut valider");
        (await StatutAsync(p, n)).Should().Be(StatutDePhase.Validee);
    }
}
