using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Historique par élément et vérification de la chaîne d'empreintes sur pg-test (P9-T05). D1 (dir) → V1 (chefV) → S1 (chefS ; a1 membre, a2 observateur).
/// Projets créés par le directeur, affectés à V1 puis S1 : EN_COURS.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class HistoriqueApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefV2", "chefS", "a1", "a2"];
        foreach (var k in agents.Concat(["D1", "V1", "V2", "S1"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, N("D1"), "dir"),
            ("V1", "DIVISION", "D1", $"{N("D1")}.{N("V1")}", "chefV"),
            ("V2", "DIVISION", "D1", $"{N("D1")}.{N("V2")}", "chefV2"),
            ("S1", "SERVICE", "V1", $"{N("D1")}.{N("V1")}.{N("S1")}", "chefS"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["a1"] = rattachement["a2"] = "S1";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30):yyyy-MM-dd}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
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

    /// <summary>Projet EN_COURS porté par S1 avec une phase et les tâches demandées (titres = clés du dictionnaire rendu).</summary>
    private async Task<(Guid Projet, Dictionary<string, Guid> Taches)> ProjetAsync(WebApplicationFactory<Program> f, params string[] titres)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet tickets", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        var chef = Client(f, "chefS");
        foreach (var (agent, role) in new[] { ("a1", RoleDeProjet.Membre), ("a2", RoleDeProjet.Observateur) })
        {
            (await chef.PostAsJsonAsync(Url(p, "membres"), new AjouterMembreDto(Id(agent), role))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        await Executer($"UPDATE planif.phase SET est_supprime = true WHERE projet_id = '{p}'");
        var ph = await chef.PostAsJsonAsync(Url(p, "phases"), new SaisiePhaseDto("Réalisation"));
        ph.StatusCode.Should().Be(HttpStatusCode.Created, await ph.Content.ReadAsStringAsync());
        var phaseId = (await ph.Content.ReadFromJsonAsync<PhaseDto>())!.Id;
        var taches = new Dictionary<string, Guid>();
        foreach (var t in titres)
        {
            var rt = await chef.PostAsJsonAsync(Url(p, "taches"), new SaisieTacheDto(t, phaseId));
            rt.StatusCode.Should().Be(HttpStatusCode.Created, await rt.Content.ReadAsStringAsync());
            taches[t] = (await rt.Content.ReadFromJsonAsync<TacheDto>())!.Id;
        }

        return (p, taches);
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<Guid> TypeAsync(string code = "BUG") =>
        Guid.Parse((await ScalarAsync($"SELECT id FROM planif.type_ticket WHERE code = '{code}' AND NOT est_supprime"))!);

    private async Task<uint> VersionTacheAsync(Guid tache) => uint.Parse((await ScalarAsync($"SELECT xmin::text FROM planif.tache WHERE id = '{tache}'"))!, CultureInfo.InvariantCulture);

    private Task EtatTacheAsync(Guid tache, string code) => Executer($"""
        UPDATE planif.tache SET statut_id = (SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id
          WHERE w.code = 'WF_TACHE' AND s.code = '{code}') WHERE id = '{tache}'
        """);

    private Task EtatTicketAsync(Guid ticket, string code) => Executer($"""
        UPDATE planif.ticket SET statut_id = (SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id
          WHERE w.code = 'WF_TICKET' AND s.code = '{code}') WHERE id = '{ticket}'
        """);

    private async Task<TicketDto> CreerTicketAsync(HttpClient c, Guid p, Guid tache, string titre, bool bloquant = false, string type = "BUG")
    {
        var r = await c.PostAsJsonAsync(Url(p, "tickets"), new SaisieTicketDto(titre, tache, await TypeAsync(type), EstBloquant: bloquant));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<TicketDto>())!;
    }

    private static int Suffixe(string numero) => int.Parse(numero[(numero.LastIndexOf("-T", StringComparison.Ordinal) + 2)..], CultureInfo.InvariantCulture);
    private async Task<(Guid Projet, Guid Ticket, List<HistoriqueDto> Frise)> TicketModifie3FoisAsync(WebApplicationFactory<Program> f)
    {
        var (p, t) = await ProjetAsync(f, "A");
        var chef = Client(f, "chefS");
        var ticket = await CreerTicketAsync(chef, p, t["A"], "Un");
        var version = ticket.Version;
        foreach (var titre in new[] { "Deux", "Trois", "Quatre" })
        {
            var r = await chef.PutAsJsonAsync(Url(p, $"tickets/{ticket.Id}"), new SaisieTicketDto(titre, Version: version));
            r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
            version = (await r.Content.ReadFromJsonAsync<TicketDto>())!.Version;
        }

        return (p, ticket.Id, (await chef.GetFromJsonAsync<List<HistoriqueDto>>($"/api/historique/Ticket/{ticket.Id}"))!);
    }

    [Fact]
    public async Task La_frise_d_un_ticket_modifie_3_fois_contient_3_modifications_dans_l_ordre_et_respecte_le_perimetre()
    {
        await using var f = Fabrique();
        var (_, ticket, frise) = await TicketModifie3FoisAsync(f);

        frise.Select(h => h.Action).Should().Equal("Creation", "Modification", "Modification", "Modification");
        var modifs = frise.Where(h => h.Action == "Modification").ToList();
        modifs.Should().HaveCount(3).And.OnlyContain(h => h.Champ == "titre" && h.Agent == "Prenom NomchefS");
        modifs.Select(h => (h.AncienneValeur, h.NouvelleValeur)).Should().Equal(("Un", "Deux"), ("Deux", "Trois"), ("Trois", "Quatre"));
        frise.Select(h => h.Id).Should().BeInAscendingOrder();

        (await Client(f, "chefV").GetAsync($"/api/historique/Ticket/{ticket}")).StatusCode.Should().Be(HttpStatusCode.OK, "supérieur du projet");
        (await Client(f, "chefV2").GetAsync($"/api/historique/Ticket/{ticket}")).StatusCode.Should().Be(HttpStatusCode.NotFound, "hors périmètre : 404, jamais 403");
        (await Client(f, "chefS").GetAsync($"/api/historique/Ticket/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Alteration_directe_detectee_a_la_bonne_ligne_et_verification_reservee_a_l_administration()
    {
        await using var f = Fabrique();
        var (_, _, frise) = await TicketModifie3FoisAsync(f);
        var cible = frise.Where(h => h.Action == "Modification").ElementAt(1).Id;
        var admin = Client(f, "dir");

        (await Client(f, "a1").GetAsync("/api/historique/verification")).StatusCode.Should().Be(HttpStatusCode.Forbidden, "non administrateur");
        var sain = (await admin.GetFromJsonAsync<VerificationChaineDto>("/api/historique/verification"))!;
        sain.Integre.Should().BeTrue();
        sain.Rupture.Should().BeNull();

        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand("ALTER TABLE commun.historique DISABLE TRIGGER tg_historique_lecture_seule", c).ExecuteNonQueryAsync();
        try
        {
            await new NpgsqlCommand($"UPDATE commun.historique SET nouvelle_valeur = 'Falsifie' WHERE id = {cible}", c).ExecuteNonQueryAsync();
            var v = (await admin.GetFromJsonAsync<VerificationChaineDto>("/api/historique/verification"))!;
            v.Integre.Should().BeFalse();
            v.Rupture!.LigneId.Should().Be(cible, "la première ligne altérée, pas une autre");
            v.Rupture.EmpreinteAttendue.Should().NotBe(v.Rupture.EmpreinteTrouvee);
            v.Rupture.Position.Should().Be(v.LignesVerifiees);
        }
        finally
        {
            await new NpgsqlCommand($"UPDATE commun.historique SET nouvelle_valeur = 'Trois' WHERE id = {cible}", c).ExecuteNonQueryAsync();
            await new NpgsqlCommand("ALTER TABLE commun.historique ENABLE TRIGGER tg_historique_lecture_seule", c).ExecuteNonQueryAsync();
        }

        (await admin.GetFromJsonAsync<VerificationChaineDto>("/api/historique/verification"))!.Integre.Should().BeTrue("valeur d'origine rétablie");
    }

    [Fact]
    public async Task Suppression_directe_d_une_ligne_est_detectee_sur_la_ligne_suivante()
    {
        await using var f = Fabrique();
        var (_, _, frise) = await TicketModifie3FoisAsync(f);
        var supprimee = frise[1].Id; // une modification suivie d'autres lignes
        var admin = Client(f, "dir");

        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand("DROP TABLE IF EXISTS commun.h_sauvegarde_test", c).ExecuteNonQueryAsync();
        await new NpgsqlCommand($"CREATE TABLE commun.h_sauvegarde_test AS SELECT * FROM commun.historique WHERE id = {supprimee}", c).ExecuteNonQueryAsync();
        await new NpgsqlCommand("ALTER TABLE commun.historique DISABLE TRIGGER tg_historique_lecture_seule", c).ExecuteNonQueryAsync();
        try
        {
            await new NpgsqlCommand($"DELETE FROM commun.historique WHERE id = {supprimee}", c).ExecuteNonQueryAsync();
            var suivante = (long)(await new NpgsqlCommand($"SELECT min(id) FROM commun.historique WHERE id > {supprimee}", c).ExecuteScalarAsync())!;
            var v = (await admin.GetFromJsonAsync<VerificationChaineDto>("/api/historique/verification"))!;
            v.Integre.Should().BeFalse();
            v.Rupture!.LigneId.Should().Be(suivante);
        }
        finally
        {
            await new NpgsqlCommand("INSERT INTO commun.historique OVERRIDING SYSTEM VALUE SELECT * FROM commun.h_sauvegarde_test", c).ExecuteNonQueryAsync();
            await new NpgsqlCommand("DROP TABLE commun.h_sauvegarde_test", c).ExecuteNonQueryAsync();
            await new NpgsqlCommand("ALTER TABLE commun.historique ENABLE TRIGGER tg_historique_lecture_seule", c).ExecuteNonQueryAsync();
        }

        (await admin.GetFromJsonAsync<VerificationChaineDto>("/api/historique/verification"))!.Integre.Should().BeTrue("ligne réinsérée");
    }
}
