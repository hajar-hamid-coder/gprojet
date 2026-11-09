using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Releases, notes de version et milestones (P12-T06) sur pg-test, client GitLab simulé. D1 → V1 → S1 (chefS ; a1 membre, a2 observateur) et une direction D2
/// étrangère (ext). Périmètre : 404 hors périmètre ; notes exactes entre deux tags ; 403 observateur.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ReleaseGitlabApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "a1", "a2", "ext"];
        foreach (var k in agents.Concat(["D1", "V1", "S1", "D2"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, N("D1"), "dir"),
            ("V1", "DIVISION", "D1", $"{N("D1")}.{N("V1")}", "chefV"),
            ("S1", "SERVICE", "V1", $"{N("D1")}.{N("V1")}.{N("S1")}", "chefS"),
            ("D2", "DIRECTION", null, N("D2"), "ext"),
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

    private sealed class GitlabFictif : IClientGitlab
    {
        public bool EstConfigure => true;

        public List<string> Tags { get; } = ["v1.0"];

        public List<GitlabMilestone> Milestones { get; } = [];

        public List<string> Appels { get; } = [];

        public List<GitlabCommit> Commits { get; } = [];

        public Dictionary<string, List<GitlabMergeRequestResume>> MrParCommit { get; } = [];

        public string? Description { get; private set; }

        public IReadOnlyList<string>? MilestonesRelease { get; private set; }

        public Task<IReadOnlyList<GitlabTag>> ListerTagsAsync(long depotId, CancellationToken ct = default)
        {
            Appels.Add("tags");
            return Task.FromResult<IReadOnlyList<GitlabTag>>([.. Tags.Select(t => new GitlabTag(t))]);
        }

        public Task CreerTagAsync(long depotId, string tag, string reference, CancellationToken ct = default)
        {
            depotId.Should().Be(4242);
            Appels.Add($"tag:{tag}@{reference}");
            Tags.Add(tag);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<GitlabCommit>> ListerCommitsDeBrancheAsync(long depotId, string branche, string reference, CancellationToken ct = default)
        {
            Appels.Add($"compare:{reference}..{branche}");
            return Task.FromResult<IReadOnlyList<GitlabCommit>>(Commits);
        }

        public Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDuCommitAsync(long depotId, string commit, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<GitlabMergeRequestResume>>(MrParCommit.TryGetValue(commit, out var l) ? l : []);

        public Task<IReadOnlyList<GitlabMilestone>> ListerMilestonesAsync(long depotId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<GitlabMilestone>>([.. Milestones]);

        public Task<GitlabMilestone> CreerMilestoneAsync(long depotId, string titre, string description, CancellationToken ct = default)
        {
            Appels.Add($"milestone:{titre}");
            var m = new GitlabMilestone(Milestones.Count + 1, titre);
            Milestones.Add(m);
            return Task.FromResult(m);
        }

        public Task CreerReleaseAsync(long depotId, string tag, string titre, string description, IReadOnlyList<string> milestones, CancellationToken ct = default)
        {
            Appels.Add($"release:{tag}");
            Description = description;
            MilestonesRelease = milestones;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<GitlabProjet>> ListerProjetsAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabIssue>> ListerIssuesAsync(long projetId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabGroupe> CreerGroupeAsync(string nom, string chemin, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabProjet> CreerDepotAsync(long groupeId, string nom, string chemin, string description, CancellationToken ct = default) => throw new NotSupportedException();

        public Task ProtegerBrancheAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerFichierAsync(long depotId, string branche, string chemin, string contenu, string messageCommit, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabEntreeArbre>> ListerArbreAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerBrancheAsync(long depotId, string branche, string depuis, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CommiterAsync(long depotId, string branche, string message, IReadOnlyList<GitlabActionFichier> actions, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabMergeRequest> CreerMergeRequestAsync(long depotId, string source, string cible, string titre, string description, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabBranche>> ListerBranchesAsync(long depotId, string prefixe, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDeBrancheAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabPipeline> CreerPipelineAsync(long depotId, string reference, IReadOnlyDictionary<string, string> variables, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabPipeline?> DernierPipelineAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private WebApplicationFactory<Program> Fabrique(GitlabFictif gitlab) => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        b.ConfigureServices(s => s.AddSingleton<IClientGitlab>(gitlab));
    });

    private HttpClient Client(WebApplicationFactory<Program> f, string agent)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>Projet porté par S1 (a1 membre, a2 observateur) avec un ticket « Corriger l'accès » ; un dépôt GitLab lié si demandé.</summary>
    private async Task<(Guid Projet, TicketDto Ticket, Guid Phase)> TicketAsync(WebApplicationFactory<Program> f, bool avecDepot)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet code", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        var chef = Client(f, "chefS");
        foreach (var (agent, role) in new[] { ("a1", RoleDeProjet.Membre), ("a2", RoleDeProjet.Observateur) })
        {
            (await chef.PostAsJsonAsync($"/api/projets/{p}/membres", new AjouterMembreDto(Id(agent), role))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        await Executer($"UPDATE planif.phase SET est_supprime = true WHERE projet_id = '{p}'");
        var ph = await chef.PostAsJsonAsync($"/api/projets/{p}/phases", new SaisiePhaseDto("Réalisation"));
        var phaseId = (await ph.Content.ReadFromJsonAsync<PhaseDto>())!.Id;
        var rt = await chef.PostAsJsonAsync($"/api/projets/{p}/taches", new SaisieTacheDto("A", phaseId));
        var tacheId = (await rt.Content.ReadFromJsonAsync<TacheDto>())!.Id;
        var typeId = Guid.Parse((await ScalarAsync("SELECT id FROM planif.type_ticket WHERE code = 'BUG' AND NOT est_supprime"))!);
        var rk = await chef.PostAsJsonAsync($"/api/projets/{p}/tickets", new SaisieTicketDto("Corriger l'accès", tacheId, typeId));
        rk.StatusCode.Should().Be(HttpStatusCode.Created, await rk.Content.ReadAsStringAsync());
        if (avecDepot)
        {
            await Executer($"INSERT INTO projet.depot_gitlab (projet_id, type_depot, groupe_gitlab_id, depot_gitlab_id, chemin, url_web) VALUES ('{p}', 'BACKEND', 1, 4242, 'g/backend', 'http://gl/g/backend')");
        }

        return (p, (await rk.Content.ReadFromJsonAsync<TicketDto>())!, phaseId);
    }


    private async Task<TicketDto> AutreTicketAsync(WebApplicationFactory<Program> f, Guid p, string titre)
    {
        var chef = Client(f, "chefS");
        var phase = (await chef.GetFromJsonAsync<List<PhaseDto>>($"/api/projets/{p}/phases"))![0].Id;
        var tache = (await (await chef.PostAsJsonAsync($"/api/projets/{p}/taches", new SaisieTacheDto("B", phase))).Content.ReadFromJsonAsync<TacheDto>())!.Id;
        var typeId = Guid.Parse((await ScalarAsync("SELECT id FROM planif.type_ticket WHERE code = 'BUG' AND NOT est_supprime"))!);
        var r = await chef.PostAsJsonAsync($"/api/projets/{p}/tickets", new SaisieTicketDto(titre, tache, typeId));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<TicketDto>())!;
    }

    private async Task<TicketDto> TicketEtrangerAsync(WebApplicationFactory<Program> f)
    {
        var ext = Client(f, "ext");
        var r = await ext.PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet étranger", _dev));
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Executer($"UPDATE planif.phase SET est_supprime = true WHERE projet_id = '{p}'");
        var phase = (await (await ext.PostAsJsonAsync($"/api/projets/{p}/phases", new SaisiePhaseDto("P"))).Content.ReadFromJsonAsync<PhaseDto>())!.Id;
        var tache = (await (await ext.PostAsJsonAsync($"/api/projets/{p}/taches", new SaisieTacheDto("T", phase))).Content.ReadFromJsonAsync<TacheDto>())!.Id;
        var typeId = Guid.Parse((await ScalarAsync("SELECT id FROM planif.type_ticket WHERE code = 'BUG' AND NOT est_supprime"))!);
        var rk = await ext.PostAsJsonAsync($"/api/projets/{p}/tickets", new SaisieTicketDto("Secret", tache, typeId));
        rk.StatusCode.Should().Be(HttpStatusCode.Created, await rk.Content.ReadAsStringAsync());
        return (await rk.Content.ReadFromJsonAsync<TicketDto>())!;
    }

    private static GitlabCommit Commit(string sha, string titre) => new(sha, titre, "Agent", "http://gl/c/" + sha);

    [Fact]
    public async Task Notes_listent_exactement_les_tickets_du_projet_fusionnes_entre_les_deux_tags()
    {
        var gitlab = new GitlabFictif();
        await using var f = Fabrique(gitlab);
        var (p, t1, _) = await TicketAsync(f, avecDepot: true);
        var t2 = await AutreTicketAsync(f, p, "Deuxième sujet");
        var t3 = await AutreTicketAsync(f, p, "Jamais fusionné");
        var (_, autreProjet, _) = await TicketAsync(f, avecDepot: false);
        var etranger = await TicketEtrangerAsync(f);
        gitlab.Commits.AddRange([
            Commit("c1", $"Merge branch 'feature/{t1.Numero.ToLowerInvariant()}-x' into 'main'"),
            Commit("c2", $"{t1.Numero} correctif supplémentaire"),
            Commit("c3", "Autre commit sans ticket"),
            Commit("c4", $"Cite {autreProjet.Numero} et {etranger.Numero} sans droit"),
        ]);
        gitlab.MrParCommit["c3"] = [new(7, $"{t2.Numero} : livraison", "merged", "u"), new(8, $"{t3.Numero} en cours", "opened", "u")];

        var notes = (await Client(f, "a2").GetFromJsonAsync<NotesVersionDto>($"/api/projets/{p}/gitlab/releases/notes?de=v1.0&vers=v2.0"))!;

        notes.Tickets.Should().Equal(new[] { t1.Numero, t2.Numero }.Order(StringComparer.Ordinal));
        notes.Markdown.Should().Contain($"**{t1.Numero}** : Corriger l'accès").And.Contain($"**{t2.Numero}** : Deuxième sujet")
            .And.NotContain(t3.Numero).And.NotContain(autreProjet.Numero).And.NotContain(etranger.Numero);
        gitlab.Appels.Should().Contain("compare:v1.0..v2.0");
        (await Client(f, "ext").GetAsync($"/api/projets/{p}/gitlab/releases/notes?de=v1.0&vers=v2.0")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS").GetAsync($"/api/projets/{p}/gitlab/releases/notes?de=v1.0&vers=a..b")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Publication_cree_le_tag_les_notes_le_milestone_de_phase_et_la_release_dans_cet_ordre_et_le_milestone_reste_idempotent()
    {
        var gitlab = new GitlabFictif();
        await using var f = Fabrique(gitlab);
        var (p, t1, phase) = await TicketAsync(f, avecDepot: true);
        gitlab.Commits.Add(Commit("c1", $"{t1.Numero} livré"));
        var membre = Client(f, "a1");

        var r = await membre.PostAsJsonAsync($"/api/projets/{p}/gitlab/releases", new CreerReleaseDto("v2.0", "v1.0", PhaseId: phase));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var release = (await r.Content.ReadFromJsonAsync<ReleaseGitlabDto>())!;

        gitlab.Appels.Should().Equal("tags", "tag:v2.0@main", "compare:v1.0..v2.0", "milestone:Réalisation", "release:v2.0");
        gitlab.MilestonesRelease.Should().Equal("Réalisation");
        gitlab.Description.Should().Contain(t1.Numero);
        release.Milestone.Should().Be("Réalisation");
        release.Notes.Tickets.Should().Equal(t1.Numero);

        var m = await membre.PostAsync($"/api/projets/{p}/gitlab/phases/{phase}/milestone", null);
        (await m.Content.ReadFromJsonAsync<MilestonePhaseDto>())!.Titre.Should().Be("Réalisation");
        gitlab.Milestones.Should().ContainSingle();
    }

    [Fact]
    public async Task Observateur_ne_publie_pas_403_validation_400_et_hors_perimetre_404()
    {
        var gitlab = new GitlabFictif();
        await using var f = Fabrique(gitlab);
        var (p, _, phase) = await TicketAsync(f, avecDepot: true);
        var dto = new CreerReleaseDto("v2.0", "v1.0");

        (await Client(f, "a2").PostAsJsonAsync($"/api/projets/{p}/gitlab/releases", dto)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "a2").PostAsync($"/api/projets/{p}/gitlab/phases/{phase}/milestone", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "ext").PostAsJsonAsync($"/api/projets/{p}/gitlab/releases", dto)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p}/gitlab/releases", dto with { Tag = "a..b" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p}/gitlab/releases", dto with { PhaseId = Guid.NewGuid() })).StatusCode.Should().Be(HttpStatusCode.NotFound);
        gitlab.Appels.Should().BeEmpty();
    }
}
