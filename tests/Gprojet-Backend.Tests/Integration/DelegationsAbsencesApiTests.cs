using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Services.Organisation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Délégations, absences, jours fériés et calendrier sur pg-test. D1 (dir1) : V1 (chef1) puis S1 (agS1, simple) ; V2 (chef2).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class DelegationsAbsencesApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private string Chemin(params string[] cles) => string.Join('.', cles.Select(c => Id(c).ToString("N")));

    public async Task InitializeAsync()
    {
        string[] agents = ["dir1", "chef1", "chef2", "agS1", "simple"];
        foreach (var k in agents.Concat(["D1", "V1", "V2", "S1"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new (string Cle, string Niveau, string? Parent, string Chemin)[]
        {
            ("D1", "DIRECTION", null, Chemin("D1")), ("V1", "DIVISION", "D1", Chemin("D1", "V1")),
            ("V2", "DIVISION", "D1", Chemin("D1", "V2")), ("S1", "SERVICE", "V1", Chemin("D1", "V1", "S1")),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var affectation = new Dictionary<string, string> { ["dir1"] = "D1", ["chef1"] = "V1", ["chef2"] = "V2", ["agS1"] = "S1", ["simple"] = "S1" };
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}{_sfx}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(affectation[a])}');\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(affectation[a])}', '{Aujourdhui.AddDays(-30):yyyy-MM-dd}');\n"));
        sql += $"""
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("dir1")}' WHERE id = '{Id("D1")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("chef1")}' WHERE id = '{Id("V1")}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{Id("chef2")}' WHERE id = '{Id("V2")}';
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

    private CreerDelegationDto Delegation(string entite, string delegataire, int debut, int fin, bool creer = true, bool affecter = false) =>
        new(Id(delegataire), Id(entite), Aujourdhui.AddDays(debut), Aujourdhui.AddDays(fin), "Congé", creer, affecter, false);

    private static async Task<bool> PeutAsync(WebApplicationFactory<Program> f, Guid agent, DroitDelegable droit, string chemin, DateOnly jour)
    {
        using var scope = f.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IDroitsService>().PeutAsync(agent, droit, chemin, jour);
    }

    [Fact]
    public async Task Une_delegation_active_donne_le_droit_de_creer_un_projet_mais_pas_les_autres()
    {
        using var f = Fabrique();
        var cheminS1 = Chemin("D1", "V1", "S1");
        (await PeutAsync(f, Id("agS1"), DroitDelegable.CreerProjet, cheminS1, Aujourdhui)).Should().BeFalse();

        var reponse = await Client(f, "chef1").PostAsJsonAsync("/api/organisation/delegations", Delegation("V1", "agS1", -1, 5));

        reponse.StatusCode.Should().Be(HttpStatusCode.Created, await reponse.Content.ReadAsStringAsync());
        (await PeutAsync(f, Id("agS1"), DroitDelegable.CreerProjet, cheminS1, Aujourdhui)).Should().BeTrue();
        (await PeutAsync(f, Id("agS1"), DroitDelegable.CreerProjet, Chemin("D1", "V1"), Aujourdhui)).Should().BeTrue();
        (await PeutAsync(f, Id("agS1"), DroitDelegable.Affecter, cheminS1, Aujourdhui)).Should().BeFalse();
        (await PeutAsync(f, Id("agS1"), DroitDelegable.CreerProjet, Chemin("D1", "V2"), Aujourdhui)).Should().BeFalse("V2 n'est pas couverte");
        (await PeutAsync(f, Id("chef1"), DroitDelegable.Valider, cheminS1, Aujourdhui)).Should().BeTrue("un chef a tous les droits sur son sous-arbre");
        (await PeutAsync(f, Id("chef2"), DroitDelegable.CreerProjet, cheminS1, Aujourdhui)).Should().BeFalse();
    }

    [Fact]
    public async Task Une_delegation_hors_dates_ne_donne_aucun_droit()
    {
        using var f = Fabrique();
        var reponse = await Client(f, "chef1").PostAsJsonAsync("/api/organisation/delegations", Delegation("V1", "agS1", 10, 20));

        reponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var cheminS1 = Chemin("D1", "V1", "S1");
        (await PeutAsync(f, Id("agS1"), DroitDelegable.CreerProjet, cheminS1, Aujourdhui)).Should().BeFalse();
        (await PeutAsync(f, Id("agS1"), DroitDelegable.CreerProjet, cheminS1, Aujourdhui.AddDays(15))).Should().BeTrue();
        (await PeutAsync(f, Id("agS1"), DroitDelegable.CreerProjet, cheminS1, Aujourdhui.AddDays(21))).Should().BeFalse();
    }

    [Fact]
    public async Task Seul_le_responsable_de_l_entite_delegue_et_les_donnees_sont_controlees()
    {
        using var f = Fabrique();

        var autreChef = await Client(f, "chef2").PostAsJsonAsync("/api/organisation/delegations", Delegation("V1", "agS1", -1, 5));
        var simple = await Client(f, "simple").PostAsJsonAsync("/api/organisation/delegations", Delegation("S1", "agS1", -1, 5));
        var soiMeme = await Client(f, "chef1").PostAsJsonAsync("/api/organisation/delegations", Delegation("V1", "chef1", -1, 5));
        var echue = await Client(f, "chef1").PostAsJsonAsync("/api/organisation/delegations", Delegation("V1", "agS1", -9, -5));
        var inversee = await Client(f, "chef1").PostAsJsonAsync("/api/organisation/delegations", Delegation("V1", "agS1", 5, 1));
        var sansDroit = await Client(f, "chef1").PostAsJsonAsync("/api/organisation/delegations", Delegation("V1", "agS1", -1, 5, creer: false));

        autreChef.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        simple.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        soiMeme.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        echue.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        inversee.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        sansDroit.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task La_revocation_est_logique_et_reservee_au_delegant()
    {
        using var f = Fabrique();
        var creee = (await (await Client(f, "chef1").PostAsJsonAsync("/api/organisation/delegations", Delegation("V1", "agS1", -1, 5)))
            .Content.ReadFromJsonAsync<DelegationDto>())!;

        var parDelegataire = await Client(f, "agS1").DeleteAsync($"/api/organisation/delegations/{creee.Id}");
        var parTiers = await Client(f, "chef2").DeleteAsync($"/api/organisation/delegations/{creee.Id}");
        var recues = await Client(f, "agS1").GetFromJsonAsync<DelegationDto[]>("/api/organisation/delegations");
        var revoquee = await Client(f, "chef1").DeleteAsync($"/api/organisation/delegations/{creee.Id}");

        creee.DelegantNom.Should().NotBeNullOrWhiteSpace();
        creee.DelegataireNom.Should().NotBeNullOrWhiteSpace();
        creee.EntiteLibelle.Should().NotBeNullOrWhiteSpace();
        recues!.Single().Should().BeEquivalentTo(creee, o => o.Excluding(d => d.Version));
        parDelegataire.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        parTiers.StatusCode.Should().Be(HttpStatusCode.NotFound);
        recues.Should().ContainSingle().Which.Id.Should().Be(creee.Id);
        revoquee.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ScalarAsync($"SELECT est_supprime FROM org.delegation WHERE id = '{creee.Id}'")).Should().Be("True");
        (await PeutAsync(f, Id("agS1"), DroitDelegable.CreerProjet, Chemin("D1", "V1", "S1"), Aujourdhui)).Should().BeFalse();
    }

    [Fact]
    public async Task Les_absences_respectent_le_perimetre_et_refusent_les_chevauchements()
    {
        using var f = Fabrique();
        var debut = Aujourdhui.AddDays(40);
        DeclarerAbsenceDto Absence(Guid? agent, int d, int fin, bool demi = false) => new(agent, debut.AddDays(d), debut.AddDays(fin), TypeAbsenceDto.Conge, demi, null);

        var propre = await Client(f, "agS1").PostAsJsonAsync("/api/organisation/absences", Absence(null, 0, 2));
        var parChef = await Client(f, "chef1").PostAsJsonAsync("/api/organisation/absences", Absence(Id("simple"), 0, 0));
        var horsPerimetre = await Client(f, "chef2").PostAsJsonAsync("/api/organisation/absences", Absence(Id("agS1"), 10, 10));
        var chevauche = await Client(f, "agS1").PostAsJsonAsync("/api/organisation/absences", Absence(null, 2, 3));
        var demiMultiJours = await Client(f, "agS1").PostAsJsonAsync("/api/organisation/absences", Absence(null, 20, 21, demi: true));
        var lecture = await Client(f, "chef1").GetFromJsonAsync<AbsenceDto[]>($"/api/organisation/absences?agentId={Id("agS1")}&annee={debut.Year}");
        var lectureHors = await Client(f, "chef2").GetAsync($"/api/organisation/absences?agentId={Id("agS1")}");

        propre.StatusCode.Should().Be(HttpStatusCode.Created, await propre.Content.ReadAsStringAsync());
        parChef.StatusCode.Should().Be(HttpStatusCode.Created);
        horsPerimetre.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        chevauche.StatusCode.Should().Be(HttpStatusCode.Conflict);
        demiMultiJours.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        lecture.Should().ContainSingle(a => a.DateDebut == debut);
        lectureHors.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var absence = (await propre.Content.ReadFromJsonAsync<AbsenceDto>())!;
        (await Client(f, "chef2").DeleteAsync($"/api/organisation/absences/{absence.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "agS1").DeleteAsync($"/api/organisation/absences/{absence.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client(f, "agS1").GetFromJsonAsync<string[]>("/api/organisation/absences/types")).Should().Contain("Conge");
    }

    [Fact]
    public async Task Les_jours_ouvres_excluent_week_ends_feries_et_absences()
    {
        using var f = Fabrique();
        var lundi = new DateOnly(2031, 3, 3);
        lundi.DayOfWeek.Should().Be(DayOfWeek.Monday);

        var ferie = await Client(f, "dir1").PostAsJsonAsync("/api/organisation/jours-feries", new DefinirJourFerieDto(lundi.AddDays(2), "Fête de test"));
        var doublon = await Client(f, "dir1").PostAsJsonAsync("/api/organisation/jours-feries", new DefinirJourFerieDto(lundi.AddDays(2), "Doublon"));
        var interdit = await Client(f, "simple").PostAsJsonAsync("/api/organisation/jours-feries", new DefinirJourFerieDto(lundi.AddDays(9), "Interdit"));
        var demi = await Client(f, "agS1").PostAsJsonAsync("/api/organisation/absences", new DeclarerAbsenceDto(null, lundi.AddDays(3), lundi.AddDays(3), TypeAbsenceDto.Maladie, true, null));

        ferie.StatusCode.Should().Be(HttpStatusCode.Created, await ferie.Content.ReadAsStringAsync());
        doublon.StatusCode.Should().Be(HttpStatusCode.Conflict);
        interdit.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        demi.StatusCode.Should().Be(HttpStatusCode.Created, await demi.Content.ReadAsStringAsync());
        (await Client(f, "simple").GetFromJsonAsync<JourFerieDto[]>("/api/organisation/jours-feries?annee=2031")).Should().ContainSingle(j => j.DateFerie == lundi.AddDays(2));

        using (var scope = f.Services.CreateScope())
        {
            var calendrier = scope.ServiceProvider.GetRequiredService<ICalendrierService>();
            (await calendrier.JoursOuvresAsync(Id("agS1"), lundi, lundi.AddDays(6))).Should().Be(3.5m);
            (await calendrier.JoursOuvresAsync(Id("simple"), lundi, lundi.AddDays(6))).Should().Be(4m);
            (await calendrier.JoursOuvresAsync(Id("simple"), lundi, lundi)).Should().Be(1m);
        }

        var id = (await ferie.Content.ReadFromJsonAsync<JourFerieDto>())!.Id;
        (await Client(f, "dir1").DeleteAsync($"/api/organisation/jours-feries/{id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
