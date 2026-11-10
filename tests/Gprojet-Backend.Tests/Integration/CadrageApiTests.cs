using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Web.Hubs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Brainstorming et tableau blanc sur pg-test (P14-T02). D1 → V1 (chefV) → S1 (chefS ; a1 membre, a2 observateur, a3 hors équipe), S2 (chefS2 ; b1).
/// Le projet est créé par le directeur, affecté à V1 puis S1. Test de validation : à deux clients SignalR, un post-it ajouté par l'un
/// apparaît chez l'autre (même session) et pas ailleurs ; la conversion crée l'exigence liée.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class CadrageApiTests(PgTestFixture pg) : IAsyncLifetime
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
        string[] agents = ["dir", "chefV", "chefS", "chefS2", "a1", "a2", "a3", "b1"];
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
        foreach (var a in new[] { "a1", "a2", "a3" })
        {
            rattachement[a] = "S1";
        }

        rattachement["b1"] = "S2";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}');\n"));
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

    private static string Url(Guid projet, string suite) => $"/api/projets/{projet}/cadrage/{suite}";

    private async Task<Guid> ProjetAsync(WebApplicationFactory<Program> f)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet cadrage", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        foreach (var (agent, role) in new[] { ("a1", RoleDeProjet.Membre), ("a2", RoleDeProjet.Observateur) })
        {
            (await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p}/membres", new AjouterMembreDto(Id(agent), role))).StatusCode.Should().Be(HttpStatusCode.Created);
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

    /// <summary>Session ouverte, animée par <paramref name="animateur"/> (chefS par défaut : chef, donc animateur et habilité à convertir).</summary>
    private async Task<SessionAtelierDto> SessionAsync(WebApplicationFactory<Program> f, Guid p, bool anonyme = false, string animateur = "chefS")
    {
        var r = await Client(f, animateur).PostAsJsonAsync(Url(p, "sessions"), new SaisieSessionAtelierDto("Atelier", TypeDAtelier.Libre, anonyme));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var s = (await r.Content.ReadFromJsonAsync<SessionAtelierDto>())!;
        var o = await Client(f, animateur).PostAsync(Url(p, $"sessions/{s.Id}/ouverture"), null);
        o.StatusCode.Should().Be(HttpStatusCode.OK, await o.Content.ReadAsStringAsync());
        return (await o.Content.ReadFromJsonAsync<SessionAtelierDto>())!;
    }

    private async Task<PostItDto> PostItAsync(WebApplicationFactory<Program> f, Guid p, Guid s, string agent, string texte = "Une idée")
    {
        var r = await Client(f, agent).PostAsJsonAsync(Url(p, $"sessions/{s}/post-its"), new SaisiePostItDto(texte, "Col 1", 10, 20));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<PostItDto>())!;
    }

    private async Task<(HubConnection Cx, List<EvenementCadrageDto> Recus)> ConnecterAsync(WebApplicationFactory<Program> f, string agent, Guid projet, Guid session)
    {
        var recus = new List<EvenementCadrageDto>();
        var cx = new HubConnectionBuilder()
            .WithUrl(new Uri(f.Server.BaseAddress, CadrageHub.Chemin), o =>
            {
                o.HttpMessageHandlerFactory = _ => f.Server.CreateHandler();
                o.Transports = HttpTransportType.LongPolling; // le serveur de test n'ouvre pas de WebSocket
                o.Headers.Add(DevAuthHandler.EnTete, Mat(agent));
            })
            .Build();
        cx.On<EvenementCadrageDto>(CadrageHub.MethodeClient, e => { lock (recus) { recus.Add(e); } });
        await cx.StartAsync();
        await cx.InvokeAsync("RejoindreSession", projet, session);
        return (cx, recus);
    }

    private static async Task<bool> AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
        {
            await Task.Delay(50);
        }

        return condition();
    }

    private static int Nb(List<EvenementCadrageDto> l)
    {
        lock (l) { return l.Count; }
    }

    [Fact]
    public async Task Un_post_it_ajoute_par_un_client_apparait_chez_l_autre_de_la_meme_session_et_nulle_part_ailleurs()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var s = await SessionAsync(f, p);
        var autre = await SessionAsync(f, p);
        var (cxA, recusA) = await ConnecterAsync(f, "a1", p, s.Id);
        var (cxB, recusB) = await ConnecterAsync(f, "chefS", p, s.Id);
        var (cxC, recusC) = await ConnecterAsync(f, "a1", p, autre.Id);
        try
        {
            var cree = await PostItAsync(f, p, s.Id, "a1", "Hello <b>monde</b>");

            (await AttendreAsync(() => Nb(recusB) == 1)).Should().BeTrue("le second client de la session reçoit le post-it");
            EvenementCadrageDto e;
            lock (recusB) { e = recusB[0]; }
            e.Type.Should().Be(TypesEvenementCadrage.PostItAjoute);
            e.PostIt!.Should().Match<PostItDto>(x => x.Id == cree.Id && x.Libelle == "Hello <b>monde</b>" && x.Auteur == "Prenom Noma1" && !x.EstMien);
            (await AttendreAsync(() => Nb(recusA) == 1)).Should().BeTrue("l'émetteur, membre du groupe, reçoit aussi l'écho");

            await Task.Delay(300);
            Nb(recusC).Should().Be(0, "un client d'une autre session ne reçoit rien");

            // Hors périmètre : rejoindre est refusé, aucun événement.
            var act = async () => await ConnecterAsync(f, "b1", p, s.Id);
            await act.Should().ThrowAsync<HubException>();
            var chef2 = async () => await ConnecterAsync(f, "chefS2", p, s.Id);
            await chef2.Should().ThrowAsync<HubException>();

            // Déplacement, modification, vote, suppression : un événement chacun.
            var cA = Client(f, "a1");
            (await cA.PutAsJsonAsync(Url(p, $"sessions/{s.Id}/post-its/{cree.Id}/position"), new DeplacerPostItDto(50, 60, "Col 2"))).StatusCode.Should().Be(HttpStatusCode.OK);
            (await Client(f, "chefS").PostAsync(Url(p, $"sessions/{s.Id}/post-its/{cree.Id}/votes"), null)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await cA.DeleteAsync(Url(p, $"sessions/{s.Id}/post-its/{cree.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
            (await AttendreAsync(() => Nb(recusB) == 4)).Should().BeTrue();
            lock (recusB)
            {
                recusB.Select(x => x.Type).Should().Equal(TypesEvenementCadrage.PostItAjoute, TypesEvenementCadrage.PostItDeplace, TypesEvenementCadrage.VoteChange, TypesEvenementCadrage.PostItSupprime);
                recusB[1].PostIt!.Should().Match<PostItDto>(x => x.PositionX == 50 && x.Groupe == "Col 2");
                recusB[2].Should().Match<EvenementCadrageDto>(x => x.NbVotes == 1 && x.PostItId == cree.Id);
            }
        }
        finally
        {
            await cxA.DisposeAsync();
            await cxB.DisposeAsync();
            await cxC.DisposeAsync();
        }
    }

    [Fact]
    public async Task Mode_anonyme_l_auteur_est_absent_des_DTO_des_evenements_et_des_votes()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var s = await SessionAsync(f, p, anonyme: true);
        var (cxB, recusB) = await ConnecterAsync(f, "chefS", p, s.Id);
        try
        {
            var cree = await PostItAsync(f, p, s.Id, "a1");
            cree.Auteur.Should().BeNull();
            cree.EstMien.Should().BeTrue("l'auteur sait que c'est le sien, personne d'autre");

            (await Client(f, "a1").PostAsync(Url(p, $"sessions/{s.Id}/post-its/{cree.Id}/votes"), null)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await AttendreAsync(() => Nb(recusB) == 2)).Should().BeTrue();
            lock (recusB)
            {
                recusB[0].PostIt!.Auteur.Should().BeNull();
                recusB[0].PostIt!.EstMien.Should().BeFalse();
                recusB[1].PostIt.Should().BeNull("l'événement de vote ne porte que le total");
                recusB[1].NbVotes.Should().Be(1);
            }

            foreach (var agent in new[] { "chefS", "a2", "a1" })
            {
                var liste = (await Client(f, agent).GetFromJsonAsync<List<PostItDto>>(Url(p, $"sessions/{s.Id}/post-its")))!;
                liste.Should().ContainSingle().Which.Auteur.Should().BeNull();
                liste[0].EstMien.Should().Be(agent == "a1");
            }

            var json = await Client(f, "chefS").GetStringAsync(Url(p, $"sessions/{s.Id}/post-its"));
            json.Should().NotContain("Noma1").And.NotContain(Id("a1").ToString());

            // Seul le service sait qui a écrit : un autre agent non animateur ne peut pas modifier le post-it d'autrui.
            (await Client(f, "a2").PutAsJsonAsync(Url(p, $"sessions/{s.Id}/post-its/{cree.Id}"), new SaisiePostItDto("x"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await Client(f, "a1").PutAsJsonAsync(Url(p, $"sessions/{s.Id}/post-its/{cree.Id}"), new SaisiePostItDto("modifié"))).StatusCode.Should().Be(HttpStatusCode.OK);
        }
        finally
        {
            await cxB.DisposeAsync();
        }
    }

    [Fact]
    public async Task Vote_unique_par_agent_et_par_post_it_limite_par_session_et_retrait()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var s = await SessionAsync(f, p);
        var c = Client(f, "a1");
        var postIts = new List<PostItDto>();
        for (var i = 0; i < 6; i++)
        {
            postIts.Add(await PostItAsync(f, p, s.Id, "a1", $"P{i}"));
        }

        (await c.PostAsync(Url(p, $"sessions/{s.Id}/post-its/{postIts[0].Id}/votes"), null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await c.PostAsync(Url(p, $"sessions/{s.Id}/post-its/{postIts[0].Id}/votes"), null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        for (var i = 1; i < LimitesCadrage.VotesParAgentEtSession; i++)
        {
            (await c.PostAsync(Url(p, $"sessions/{s.Id}/post-its/{postIts[i].Id}/votes"), null)).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        (await c.PostAsync(Url(p, $"sessions/{s.Id}/post-its/{postIts[5].Id}/votes"), null)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "limite de votes par agent et par session");

        var retire = await c.DeleteAsync(Url(p, $"sessions/{s.Id}/post-its/{postIts[0].Id}/votes"));
        retire.StatusCode.Should().Be(HttpStatusCode.OK);
        (await retire.Content.ReadFromJsonAsync<PostItDto>())!.Should().Match<PostItDto>(x => x.NbVotes == 0 && !x.AVote);
        (await c.DeleteAsync(Url(p, $"sessions/{s.Id}/post-its/{postIts[0].Id}/votes"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await c.PostAsync(Url(p, $"sessions/{s.Id}/post-its/{postIts[5].Id}/votes"), null)).StatusCode.Should().Be(HttpStatusCode.OK, "un vote retiré libère une voix");
    }

    [Fact]
    public async Task Conversion_d_un_post_it_cree_l_exigence_liee_une_seule_fois_et_reservee_a_l_animateur_ou_au_chef()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var s = await SessionAsync(f, p);
        var postIt = await PostItAsync(f, p, s.Id, "a1", "Exporter en PDF");
        var url = Url(p, $"sessions/{s.Id}/post-its/{postIt.Id}/convertir-exigence");

        (await Client(f, "a1").PostAsJsonAsync(url, new ConvertirEnExigenceDto())).StatusCode.Should().Be(HttpStatusCode.Forbidden, "a1 ne l'anime pas et n'est pas chef");
        (await Client(f, "a2").PostAsJsonAsync(url, new ConvertirEnExigenceDto())).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var r = await Client(f, "chefS").PostAsJsonAsync(url, new ConvertirEnExigenceDto(TypeDeExigence.NonFonctionnelle, PrioriteDeExigence.Must));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var exigence = (await r.Content.ReadFromJsonAsync<ExigenceDto>())!;
        exigence.Should().Match<ExigenceDto>(e => e.Code == "EXG-001" && e.Titre == "Exporter en PDF" && e.PostItId == postIt.Id && e.Statut == StatutDeExigence.Brouillon
            && e.TypeExigence == TypeDeExigence.NonFonctionnelle && e.Priorite == PrioriteDeExigence.Must && e.ProjetId == p);

        (await Client(f, "chefS").PostAsJsonAsync(url, new ConvertirEnExigenceDto())).StatusCode.Should().Be(HttpStatusCode.Conflict, "une seule exigence par post-it");
        (await ScalarAsync($"SELECT count(*) FROM exigences.exigence WHERE post_it_id = '{postIt.Id}'")).Should().Be("1");
        (await Client(f, "a2").GetFromJsonAsync<List<PostItDto>>(Url(p, $"sessions/{s.Id}/post-its")))!.Single().ExigenceCode.Should().Be("EXG-001");

        // Idées : numéros IDE par projet, conversion en EXG-002, idempotente, idée convertie non modifiable.
        var idees = Client(f, "a1");
        var i1 = (await (await idees.PostAsJsonAsync(Url(p, "idees"), new SaisieIdeeDto("Portail citoyen", Problematique: "Trop de files"))).Content.ReadFromJsonAsync<IdeeDto>())!;
        var i2 = (await (await idees.PostAsJsonAsync(Url(p, "idees"), new SaisieIdeeDto("Deuxième"))).Content.ReadFromJsonAsync<IdeeDto>())!;
        (i1.Code, i2.Code).Should().Be(("IDE-001", "IDE-002"));
        var c = await idees.PostAsJsonAsync(Url(p, $"idees/{i1.Id}/convertir-exigence"), new ConvertirEnExigenceDto());
        c.StatusCode.Should().Be(HttpStatusCode.Created, await c.Content.ReadAsStringAsync());
        (await c.Content.ReadFromJsonAsync<ExigenceDto>())!.Should().Match<ExigenceDto>(e => e.Code == "EXG-002" && e.IdeeId == i1.Id && e.Description == "Trop de files");
        (await idees.PostAsJsonAsync(Url(p, $"idees/{i1.Id}/convertir-exigence"), new ConvertirEnExigenceDto())).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await idees.PutAsJsonAsync(Url(p, $"idees/{i1.Id}"), new SaisieIdeeDto("Autre"))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await idees.GetFromJsonAsync<List<IdeeDto>>(Url(p, "idees")))!.Select(i => i.Statut).Should().Equal(StatutDeIdee.Convertie, StatutDeIdee.Proposee);
        (await Client(f, "a2").PostAsJsonAsync(Url(p, "idees"), new SaisieIdeeDto("Interdit"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await idees.PutAsJsonAsync(Url(p, $"idees/{i2.Id}"), new SaisieIdeeDto("Deux", Statut: StatutDeIdee.Convertie))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await idees.DeleteAsync(Url(p, $"idees/{i2.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var i3 = (await (await idees.PostAsJsonAsync(Url(p, "idees"), new SaisieIdeeDto("Troisième"))).Content.ReadFromJsonAsync<IdeeDto>())!;
        i3.Code.Should().Be("IDE-003", "un numéro supprimé n'est pas réutilisé");
    }

    [Fact]
    public async Task Modeles_d_atelier_classement_RICE_et_note_de_cadrage_telechargeable()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var chef = Client(f, "chefS");

        // Session SWOT anonyme : le groupe est validé contre les colonnes du modèle (422).
        var r = await chef.PostAsJsonAsync(Url(p, "sessions"), new SaisieSessionAtelierDto("SWOT", TypeDAtelier.Swot, EstAnonyme: true));
        var swot = (await r.Content.ReadFromJsonAsync<SessionAtelierDto>())!;
        (await chef.PostAsync(Url(p, $"sessions/{swot.Id}/ouverture"), null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "a1").PostAsJsonAsync(Url(p, $"sessions/{swot.Id}/post-its"), new SaisiePostItDto("Colonne inconnue", "AUTRE", 0, 0))).StatusCode.Should().Be((HttpStatusCode)422);
        (await Client(f, "a1").PostAsJsonAsync(Url(p, $"sessions/{swot.Id}/post-its"), new SaisiePostItDto("Dépendance **fournisseur** [x](http://evil)\n# titre", "MENACES", 0, 0))).StatusCode.Should().Be(HttpStatusCode.Created);

        // Scoring : RICE (1000 x 2 x 0,8) / 4 = 400 ; valeur / effort ; erreurs 400 ; observateur 403.
        var a1 = Client(f, "a1");
        var i1 = (await (await a1.PostAsJsonAsync(Url(p, "idees"), new SaisieIdeeDto("Portail", Statut: StatutDeIdee.Retenue))).Content.ReadFromJsonAsync<IdeeDto>())!;
        var i2 = (await (await a1.PostAsJsonAsync(Url(p, "idees"), new SaisieIdeeDto("Messagerie", Statut: StatutDeIdee.Retenue))).Content.ReadFromJsonAsync<IdeeDto>())!;
        await a1.PostAsJsonAsync(Url(p, "idees"), new SaisieIdeeDto("Sans note"));
        (await a1.PutAsJsonAsync(Url(p, $"idees/{i1.Id}/scoring"), new SaisieScoringIdeeDto(1000, 2m, 0.8m, 5, 4))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await a1.PutAsJsonAsync(Url(p, $"idees/{i2.Id}/scoring"), new SaisieScoringIdeeDto(100, 1m, 1m, 5, 2))).StatusCode.Should().Be(HttpStatusCode.OK);
        foreach (var mauvais in new[] { new SaisieScoringIdeeDto(-1, 1m, 1m, 1, 1), new SaisieScoringIdeeDto(1, 5m, 1m, 1, 1), new SaisieScoringIdeeDto(1, 1m, 2m, 1, 1), new SaisieScoringIdeeDto(1, 1m, 1m, 1, 0) })
        {
            (await a1.PutAsJsonAsync(Url(p, $"idees/{i1.Id}/scoring"), mauvais)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        (await Client(f, "a2").PutAsJsonAsync(Url(p, $"idees/{i1.Id}/scoring"), new SaisieScoringIdeeDto(1, 1m, 1m, 1, 1))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var rice = (await a1.GetFromJsonAsync<List<ClassementIdeeDto>>(Url(p, "idees/classement?methode=rice")))!;
        rice.Select(c => (c.Idee.Code, c.Rang, c.Score)).Should().Equal(("IDE-001", (int?)1, (decimal?)400m), ("IDE-002", 2, 50m), ("IDE-003", null, null));
        var ve = (await a1.GetFromJsonAsync<List<ClassementIdeeDto>>(Url(p, "idees/classement?methode=valeur_effort")))!;
        ve.Select(c => (c.Idee.Code, c.Score)).Should().Equal(("IDE-002", (decimal?)2.5m), ("IDE-001", 1.25m), ("IDE-003", null));
        (await a1.GetAsync(Url(p, "idees/classement?methode=inconnue"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client(f, "b1").GetAsync(Url(p, "idees/classement"))).StatusCode.Should().Be(HttpStatusCode.NotFound, "projet hors périmètre");

        // Note de cadrage : fichier Markdown téléchargeable, sections dans l'ordre, contenu hostile échappé, aucun auteur.
        var note = await a1.GetAsync(Url(p, "note"));
        note.StatusCode.Should().Be(HttpStatusCode.OK);
        note.Content.Headers.ContentType!.MediaType.Should().Be("text/markdown");
        note.Content.Headers.ContentDisposition!.FileName.Should().Match("note-de-cadrage-*.md");
        var md = await note.Content.ReadAsStringAsync();
        var positions = Orchestration.Cadrage.NoteCadrage.Sections.Select(t => md.IndexOf(t, StringComparison.Ordinal)).ToList();
        positions.Should().OnlyContain(x => x >= 0).And.BeInAscendingOrder();
        md.Should().Contain("1. IDE").And.Contain("score RICE : 400.00").And.Contain("Menaces : Dépendance");
        md.Should().NotContain("[x](").And.NotContain("\n# titre").And.NotContain("Nom" + "a1");
        (await Client(f, "b1").GetAsync(Url(p, "note"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS2").GetAsync(Url(p, "note"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Le_minuteur_est_calcule_par_le_serveur_et_reserve_a_l_animateur()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var s = await SessionAsync(f, p);
        var (cx, recus) = await ConnecterAsync(f, "a1", p, s.Id);
        try
        {
            (await Client(f, "a1").PostAsJsonAsync(Url(p, $"sessions/{s.Id}/minuteur"), new DemarrerMinuteurDto(5))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await Client(f, "chefS").PostAsJsonAsync(Url(p, $"sessions/{s.Id}/minuteur"), new DemarrerMinuteurDto(0))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var r = await Client(f, "chefS").PostAsJsonAsync(Url(p, $"sessions/{s.Id}/minuteur"), new DemarrerMinuteurDto(5));
            r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
            var m = (await r.Content.ReadFromJsonAsync<SessionAtelierDto>())!;
            m.DureeMinuteurMin.Should().Be(5);
            m.MinuteurFinLe.Should().Be(m.DebutLe!.Value.AddMinutes(5));
            (m.MinuteurFinLe!.Value - m.MaintenantServeur).Should().BeCloseTo(TimeSpan.FromMinutes(5), TimeSpan.FromSeconds(10));

            (await AttendreAsync(() => Nb(recus) == 1)).Should().BeTrue();
            lock (recus)
            {
                recus[0].Type.Should().Be(TypesEvenementCadrage.MinuteurDemarre);
                recus[0].Session!.Should().Match<SessionAtelierDto>(x => x.MinuteurFinLe == m.MinuteurFinLe && !x.PeutAnimer);
            }

            var arret = await Client(f, "chefS").DeleteAsync(Url(p, $"sessions/{s.Id}/minuteur"));
            (await arret.Content.ReadFromJsonAsync<SessionAtelierDto>())!.MinuteurFinLe.Should().BeNull();
            (await AttendreAsync(() => Nb(recus) == 2)).Should().BeTrue();
            lock (recus) { recus[1].Type.Should().Be(TypesEvenementCadrage.MinuteurTermine); }
        }
        finally
        {
            await cx.DisposeAsync();
        }
    }

    [Fact]
    public async Task Perimetre_observateur_session_close_et_limites()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var s = await SessionAsync(f, p);

        (await Client(f, "b1").GetAsync(Url(p, "sessions"))).StatusCode.Should().Be(HttpStatusCode.NotFound, "projet hors périmètre");
        (await Client(f, "b1").GetAsync(Url(p, $"sessions/{s.Id}/post-its"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS2").GetAsync(Url(p, "idees"))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await Client(f, "a2").GetAsync(Url(p, $"sessions/{s.Id}/post-its"))).StatusCode.Should().Be(HttpStatusCode.OK, "l'observateur lit");
        (await Client(f, "a2").PostAsJsonAsync(Url(p, $"sessions/{s.Id}/post-its"), new SaisiePostItDto("x"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var lecture = (await Client(f, "a2").GetFromJsonAsync<SessionAtelierDto>(Url(p, $"sessions/{s.Id}")))!;
        lecture.Should().Match<SessionAtelierDto>(x => !x.PeutEcrire && !x.PeutAnimer);

        // Limites : texte borné (400), nombre de post-its borné (422).
        (await Client(f, "a1").PostAsJsonAsync(Url(p, $"sessions/{s.Id}/post-its"), new SaisiePostItDto(new string('x', LimitesCadrage.LibelleMax + 1)))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client(f, "a1").PostAsJsonAsync(Url(p, $"sessions/{s.Id}/post-its"), new SaisiePostItDto(""))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await Executer($"INSERT INTO cadrage.post_it (id, session_id, libelle) SELECT uuidv7(), '{s.Id}', 'p' || g FROM generate_series(1, {LimitesCadrage.PostItsParSession}) g");
        (await Client(f, "a1").PostAsJsonAsync(Url(p, $"sessions/{s.Id}/post-its"), new SaisiePostItDto("de trop"))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        // Clôture : animateur ou chef seulement ; ensuite lecture seule (409), y compris pour le vote et le déplacement.
        var postIt = (await Client(f, "a1").GetFromJsonAsync<List<PostItDto>>(Url(p, $"sessions/{s.Id}/post-its")))!.First();
        (await Client(f, "a1").PostAsync(Url(p, $"sessions/{s.Id}/cloture"), null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "chefS").PostAsync(Url(p, $"sessions/{s.Id}/cloture"), null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client(f, "chefS").PostAsync(Url(p, $"sessions/{s.Id}/cloture"), null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "a1").PostAsJsonAsync(Url(p, $"sessions/{s.Id}/post-its"), new SaisiePostItDto("tard"))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "a1").PostAsync(Url(p, $"sessions/{s.Id}/post-its/{postIt.Id}/votes"), null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "chefS").PutAsJsonAsync(Url(p, $"sessions/{s.Id}/post-its/{postIt.Id}/position"), new DeplacerPostItDto(1, 1))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client(f, "chefS").PostAsJsonAsync(Url(p, $"sessions/{s.Id}/post-its/{postIt.Id}/convertir-exigence"), new ConvertirEnExigenceDto())).StatusCode.Should().Be(HttpStatusCode.Created, "la conversion reste possible après l'atelier");
    }

    [Fact]
    public async Task Conversions_et_votes_concurrents_du_meme_objet_donnent_un_seul_succes_et_un_409()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var s = await SessionAsync(f, p);
        var postIt = await PostItAsync(f, p, s.Id, "a1", "Concurrent");
        var urlPostIt = Url(p, $"sessions/{s.Id}/post-its/{postIt.Id}/convertir-exigence");
        var idee = (await (await Client(f, "a1").PostAsJsonAsync(Url(p, "idees"), new SaisieIdeeDto("Idée concurrente"))).Content.ReadFromJsonAsync<IdeeDto>())!;
        var urlIdee = Url(p, $"idees/{idee.Id}/convertir-exigence");

        async Task<HttpStatusCode[]> EnParallele(Func<HttpClient, Task<HttpResponseMessage>> action, string agent1, string agent2)
        {
            var c1 = Client(f, agent1);
            var c2 = Client(f, agent2);
            var r = await Task.WhenAll(Task.Run(() => action(c1)), Task.Run(() => action(c2)));
            return [.. r.Select(x => x.StatusCode).Order()];
        }

        (await EnParallele(c => c.PostAsJsonAsync(urlPostIt, new ConvertirEnExigenceDto()), "chefS", "chefS")).Should().Equal(HttpStatusCode.Created, HttpStatusCode.Conflict);
        (await ScalarAsync($"SELECT count(*) FROM exigences.exigence WHERE post_it_id = '{postIt.Id}'")).Should().Be("1");
        (await EnParallele(c => c.PostAsJsonAsync(urlIdee, new ConvertirEnExigenceDto()), "chefS", "a1")).Should().Equal(HttpStatusCode.Created, HttpStatusCode.Conflict);
        (await ScalarAsync($"SELECT count(*) FROM exigences.exigence WHERE idee_id = '{idee.Id}'")).Should().Be("1");
        (await ScalarAsync($"SELECT string_agg(numero::text, ',' ORDER BY numero) FROM exigences.exigence WHERE projet_id = '{p}'")).Should().Be("1,2");

        // Double vote simultané du même agent : un seul 200, l'autre 409 (jamais 500) ; un seul vote en base.
        (await EnParallele(c => c.PostAsync(Url(p, $"sessions/{s.Id}/post-its/{postIt.Id}/votes"), null), "a1", "a1")).Should().Equal(HttpStatusCode.OK, HttpStatusCode.Conflict);
        (await ScalarAsync($"SELECT count(*) FROM cadrage.vote WHERE post_it_id = '{postIt.Id}' AND NOT est_supprime")).Should().Be("1");
    }
}
