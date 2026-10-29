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
/// Tickets, numérotation atomique, liens et clôture de tâche sur pg-test (P6-T07, H-101). D1 (dir) → V1 (chefV) → S1 (chefS ; a1 membre, a2 observateur).
/// Projets créés par le directeur, affectés à V1 puis S1 : EN_COURS.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class TicketsApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "a1", "a2"];
        foreach (var k in agents.Concat(["D1", "V1", "S1"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, N("D1"), "dir"),
            ("V1", "DIVISION", "D1", $"{N("D1")}.{N("V1")}", "chefV"),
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

    [Fact]
    public async Task Cinquante_creations_paralleles_donnent_les_numeros_1_a_50_sans_trou_ni_doublon()
    {
        await using var f = Fabrique();
        var (p, t) = await ProjetAsync(f, "A");
        var chef = Client(f, "chefS");
        var type = await TypeAsync();

        var reponses = await Task.WhenAll(Enumerable.Range(1, 50).Select(i =>
            Task.Run(() => chef.PostAsJsonAsync(Url(p, "tickets"), new SaisieTicketDto($"Ticket {i}", t["A"], type)))));
        reponses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.Created);
        var crees = new List<TicketDto>();
        foreach (var r in reponses)
        {
            crees.Add((await r.Content.ReadFromJsonAsync<TicketDto>())!);
        }

        crees.Select(x => Suffixe(x.Numero)).Order().Should().Equal(Enumerable.Range(1, 50));
        crees.Select(x => x.Numero).Should().OnlyHaveUniqueItems();
        var liste = (await chef.GetFromJsonAsync<List<TicketDto>>(Url(p, "tickets")))!;
        liste.Should().HaveCount(50);
        liste.Select(x => x.Rang).Should().Equal(Enumerable.Range(1, 50), "les rangs restent 1..n même en création concurrente");
        liste.Select(x => Suffixe(x.Numero)).Order().Should().Equal(Enumerable.Range(1, 50));
        (await ScalarAsync($"SELECT prochain_numero_ticket FROM projet.projet WHERE id = '{p}'")).Should().Be("51");
    }

    [Fact]
    public async Task Cloture_refusee_409_tant_qu_un_ticket_bloquant_est_ouvert_puis_acceptee()
    {
        await using var f = Fabrique();
        var (p, t) = await ProjetAsync(f, "A", "B");
        var chef = Client(f, "chefS");
        var bloquant = await CreerTicketAsync(chef, p, t["A"], "Bug bloquant", bloquant: true);
        var simple = await CreerTicketAsync(chef, p, t["A"], "Détail");
        await EtatTacheAsync(t["A"], "EN_REVUE");

        async Task<HttpResponseMessage> CloreAsync(HttpClient c, Guid tache) =>
            await c.PostAsJsonAsync(Url(p, $"taches/{tache}/cloture"), new CloreTacheDto(await VersionTacheAsync(tache)));

        var refus = await CloreAsync(chef, t["A"]);
        refus.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await refus.Content.ReadAsStringAsync()).Should().Contain(bloquant.Numero).And.NotContain(simple.Numero);
        (await ScalarAsync($"SELECT s.code FROM planif.tache t JOIN planif.statut_workflow s ON s.id = t.statut_id WHERE t.id = '{t["A"]}'")).Should().Be("EN_REVUE");

        // Le bloquant rejeté (catégorie TERMINE) ne bloque plus ; un ticket non bloquant ouvert n'a jamais bloqué.
        await EtatTicketAsync(bloquant.Id, "REJETE");
        (await CloreAsync(Client(f, "a2"), t["A"])).StatusCode.Should().Be(HttpStatusCode.Forbidden, "l'observateur n'écrit pas");
        // « Terminer » est réservé aux rôles CHEF_SERVICE / CHEF_PROJET du projet : a1 devient chef de projet.
        await Executer($"UPDATE projet.membre_projet SET role_projet = 'CHEF_PROJET' WHERE projet_id = '{p}' AND agent_id = '{Id("a1")}'");
        var ok = await CloreAsync(Client(f, "a1"), t["A"]);
        ok.StatusCode.Should().Be(HttpStatusCode.OK, await ok.Content.ReadAsStringAsync());
        (await ScalarAsync($"SELECT s.code FROM planif.tache t JOIN planif.statut_workflow s ON s.id = t.statut_id WHERE t.id = '{t["A"]}'")).Should().Be("TERMINEE");
        (await ScalarAsync($"SELECT date_fin_reelle IS NOT NULL FROM planif.tache WHERE id = '{t["A"]}'")).Should().Be("True");
        (await CloreAsync(chef, t["A"])).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "déjà terminée");

        // Tâche A_FAIRE sans ticket : le workflow n'autorise pas la clôture directe (422).
        (await CloreAsync(chef, t["B"])).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await chef.PostAsJsonAsync(Url(p, $"taches/{Guid.NewGuid()}/cloture"), new CloreTacheDto(0))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Crud_rang_transition_liens_et_droits()
    {
        await using var f = Fabrique();
        var (p, t) = await ProjetAsync(f, "A", "B");
        var chef = Client(f, "chefS");
        var t1 = await CreerTicketAsync(chef, p, t["A"], "Un");
        var t2 = await CreerTicketAsync(chef, p, t["A"], "Deux", type: "VULNERABILITE");
        var t3 = await CreerTicketAsync(chef, p, t["A"], "Trois");
        new[] { t1, t2, t3 }.Select(x => x.Rang).Should().Equal(1, 2, 3);
        t1.Numero.Should().EndWith("-T1");
        t3.Numero.Should().EndWith("-T3");
        (await ScalarAsync($"SELECT s.code FROM planif.ticket k JOIN planif.statut_workflow s ON s.id = k.statut_id WHERE k.id = '{t2.Id}'")).Should().Be("IDENTIFIEE", "statut initial du workflow du type");
        t1.RapporteurId.Should().Be(Id("chefS"));

        // Modification : version périmée 409 ; assigné hors équipe 400 ; observateur 403.
        var maj = await chef.PutAsJsonAsync(Url(p, $"tickets/{t1.Id}"), new SaisieTicketDto("Un bis", AssigneId: Id("a1"), Severite: SeveriteDeTicket.Majeure, Version: t1.Version));
        maj.StatusCode.Should().Be(HttpStatusCode.OK, await maj.Content.ReadAsStringAsync());
        var apres = (await maj.Content.ReadFromJsonAsync<TicketDto>())!;
        (apres.Titre, apres.AssigneId, apres.Severite).Should().Be(("Un bis", Id("a1"), SeveriteDeTicket.Majeure));
        (await chef.PutAsJsonAsync(Url(p, $"tickets/{t1.Id}"), new SaisieTicketDto("Périmé", Version: t1.Version))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.PutAsJsonAsync(Url(p, $"tickets/{t1.Id}"), new SaisieTicketDto("X", AssigneId: Id("dir"), Version: apres.Version))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client(f, "a2").PutAsJsonAsync(Url(p, $"tickets/{t1.Id}"), new SaisieTicketDto("X", Version: apres.Version))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Création : type inconnu 400, tâche absente 404, titre vide 400.
        (await chef.PostAsJsonAsync(Url(p, "tickets"), new SaisieTicketDto("X", t["A"], Guid.NewGuid()))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync(Url(p, "tickets"), new SaisieTicketDto("X", Guid.NewGuid(), await TypeAsync()))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.PostAsJsonAsync(Url(p, "tickets"), new SaisieTicketDto("", t["A"], await TypeAsync()))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Rang : le 3e passe en tête, rangs 1..n.
        var ordre = (await (await chef.PutAsJsonAsync(Url(p, $"tickets/{t3.Id}/rang"), new DeplacerTicketDto(1))).Content.ReadFromJsonAsync<List<TicketDto>>())!;
        ordre.Select(x => x.Id).Should().Equal(t3.Id, t1.Id, t2.Id);
        ordre.Select(x => x.Rang).Should().Equal(1, 2, 3);
        (await chef.GetFromJsonAsync<List<TicketDto>>(Url(p, $"tickets?tacheId={t["B"]}")))!.Should().BeEmpty();

        // Transition : OUVERT → TERMINE n'existe pas (422) ; OUVERT → EN_COURS oui.
        var statuts = (await ScalarAsync("SELECT string_agg(s.code || ':' || s.id, ',') FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.code = 'WF_TICKET'"))!
            .Split(',').Select(x => x.Split(':')).ToDictionary(x => x[0], x => Guid.Parse(x[1]));
        var courant = (await chef.GetFromJsonAsync<List<TicketDto>>(Url(p, $"tickets?tacheId={t["A"]}")))!.Single(x => x.Id == t1.Id);
        (await chef.PostAsJsonAsync(Url(p, $"tickets/{t1.Id}/transition"), new TransiterTicketDto(statuts["TERMINE"], courant.Version))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var enCours = await chef.PostAsJsonAsync(Url(p, $"tickets/{t1.Id}/transition"), new TransiterTicketDto(statuts["EN_COURS"], courant.Version));
        enCours.StatusCode.Should().Be(HttpStatusCode.OK, await enCours.Content.ReadAsStringAsync());
        (await enCours.Content.ReadFromJsonAsync<TicketDto>())!.StatutId.Should().Be(statuts["EN_COURS"]);

        // Liens : auto-lien 400, doublon 409, cible d'un autre projet 404, lecture des deux côtés, suppression.
        (await chef.PostAsJsonAsync(Url(p, $"tickets/{t1.Id}/liens"), new SaisieLienTicketDto(t1.Id, TypeDeLienTicket.Bloque))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var lien = await chef.PostAsJsonAsync(Url(p, $"tickets/{t1.Id}/liens"), new SaisieLienTicketDto(t2.Id, TypeDeLienTicket.Bloque));
        lien.StatusCode.Should().Be(HttpStatusCode.Created, await lien.Content.ReadAsStringAsync());
        var dto = (await lien.Content.ReadFromJsonAsync<LienTicketDto>())!;
        (dto.SourceId, dto.CibleId, dto.TypeLien).Should().Be((t1.Id, t2.Id, TypeDeLienTicket.Bloque));
        (await chef.PostAsJsonAsync(Url(p, $"tickets/{t1.Id}/liens"), new SaisieLienTicketDto(t2.Id, TypeDeLienTicket.Bloque))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.PostAsJsonAsync(Url(p, $"tickets/{t1.Id}/liens"), new SaisieLienTicketDto(t2.Id, TypeDeLienTicket.LieA))).StatusCode.Should().Be(HttpStatusCode.Created);
        var (p2, taches2) = await ProjetAsync(f, "Z");
        var etranger = await CreerTicketAsync(chef, p2, taches2["Z"], "Ailleurs");
        (await chef.PostAsJsonAsync(Url(p, $"tickets/{t1.Id}/liens"), new SaisieLienTicketDto(etranger.Id, TypeDeLienTicket.LieA))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.GetFromJsonAsync<List<LienTicketDto>>(Url(p, $"tickets/{t2.Id}/liens")))!.Should().HaveCount(2);
        (await chef.DeleteAsync(Url(p, $"tickets/{t1.Id}/liens/{dto.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await chef.GetFromJsonAsync<List<LienTicketDto>>(Url(p, $"tickets/{t1.Id}/liens")))!.Should().ContainSingle();

        // Suppression : les rangs restants sont renumérotés, le numéro n'est pas réutilisé.
        (await chef.DeleteAsync(Url(p, $"tickets/{t3.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await chef.GetFromJsonAsync<List<TicketDto>>(Url(p, "tickets")))!.Select(x => (x.Id, x.Rang)).Should().Equal((t1.Id, 1), (t2.Id, 2));
        Suffixe((await CreerTicketAsync(chef, p, t["A"], "Quatre")).Numero).Should().Be(4);
    }
}
